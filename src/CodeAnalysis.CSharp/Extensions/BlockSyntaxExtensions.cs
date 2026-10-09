using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class BlockSyntaxExtensions
{
    extension(BlockSyntax body)
    {
        /// <summary>
        /// Identifies a statement-free block whose braces share a line and enclose an ordinary comment.
        /// Used to decide whether closing-brace expansion is an available width step.
        /// </summary>
        /// <example>
        /// <code>
        /// class C { void M() { /* note */ } } // true for M's body
        /// class C { void M() { } }            // false: no comment
        /// class C { void M() { return; } }    // false: contains a statement
        /// </code>
        /// </example>
        internal bool IsCompactCommentOnly(CancellationToken cancellationToken) =>
            body.Statements.Count == 0
            // Any intervening line break, including inside comment trivia, puts } on a later source line.
            // This rejects multiline interiors before the comment-presence check below.
            && body.OpenBraceToken.Span.ConnectsOnTheSameLineWith(body.CloseBraceToken.Span, body.SyntaxTree, cancellationToken)
            // Look for a comment inside the braces, whether owned by { as trailing trivia or } as leading trivia.
            // Before adding an interior comment (false):
            // class C
            // {
            //     void M() { }
            // }
            // After adding an interior comment (true):
            // class C
            // {
            //     void M() { /* note */ }
            // }
            && body.OpenBraceToken.TrailingTrivia.Concat(body.CloseBraceToken.LeadingTrivia)
                .Any(trivia => trivia.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia);

        /// <summary>
        /// Normalizes direct statement starts, the closing brace, and their boundary trivia.
        /// Preserves block-start placement, statement interiors, and inter-statement grouping.
        /// </summary>
        /// <remarks>
        /// The walker supplies code and comment baselines. <paramref name="expandForWidth"/>
        /// requests a closing-brace break; <paramref name="boundaryStatement"/> limits observation
        /// to that direct statement's two exterior boundaries. The caller visits supported descendants separately.
        /// </remarks>
        /// <example>
        /// Four-space indentation, with the body at level 1; replacing only the returned block:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M() { return; }
        /// }
        /// // After (Changed = true; the parent still owns the opening-brace placement):
        /// class C
        /// {
        ///     void M() {
        ///         return;
        ///     }
        /// }
        /// </code>
        /// </example>
        internal (BlockSyntax Node, bool Changed) ReformatInterior(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken,
            bool expandForWidth = false,
            StatementSyntax? boundaryStatement = null
        )
        {
            bool expanded =
                expandForWidth
                || body.Statements.Count > 0
                || !body.OpenBraceToken.Span.ConnectsOnTheSameLineWith(body.CloseBraceToken.Span, body.SyntaxTree, cancellationToken);

            // Both sides of each direct boundary belong to the block. Collect against one snapshot
            // so a one-token statement can receive independent leading and trailing edits.
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];
            if (boundaryStatement is not null)
            {
                // Width observation needs only the two parent-owned edges of this statement.
                int index = body.Statements.IndexOf(boundaryStatement);
                SyntaxToken preceding = index == 0 ? body.OpenBraceToken : body.Statements[index - 1].GetLastToken();
                StatementSyntax? next = index + 1 < body.Statements.Count ? body.Statements[index + 1] : null;
                SyntaxToken following = next?.GetFirstToken() ?? body.CloseBraceToken;

                NormalizeBoundary(preceding, boundaryStatement.GetFirstToken(), true);
                NormalizeBoundary(boundaryStatement.GetLastToken(), following, true);
            }
            else
            {
                SyntaxToken previous = body.OpenBraceToken;
                foreach (StatementSyntax statement in body.Statements)
                {
                    NormalizeBoundary(previous, statement.GetFirstToken(), true);
                    previous = statement.GetLastToken();
                }

                NormalizeBoundary(previous, body.CloseBraceToken, expanded);
            }

            return replacements.Count == 0
                ? (body, false)
                : (body.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);

            // Collects both sides of one block-owned boundary using the walker's code/comment indentation.
            // required forces a break; otherwise existing breaks and comment-placement rules still apply.
            // Brace-edge gaps are removed, while inter-statement grouping and directive partitions are preserved.
            // Merges into captured replacements so editing one side of a token retains earlier edits to its other side.
            // With required = true and four-space indentation, for the { / return boundary only:
            // Before:
            // class C
            // {
            //     void M() { return; }
            // }
            // After applying the collected replacements (closing-brace placement is a separate boundary):
            // class C
            // {
            //     void M() {
            //         return; }
            // }
            void NormalizeBoundary(SyntaxToken preceding, SyntaxToken following, bool required)
            {
                (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                    preceding.ReformatBoundaryTrivia(
                        following,
                        options,
                        indentationWalker.GetIndentCount(following),
                        required,
                        newLine,
                        cancellationToken,
                        preserveBlankLines: preceding != body.OpenBraceToken && following != body.CloseBraceToken,
                        commentIndentCount: indentationWalker.GetLeadingTriviaIndentCount(following),
                        preserveBlankLinesAfterFirstDirective: preceding == body.OpenBraceToken,
                        preserveBlankLinesBeforeLastDirective: following == body.CloseBraceToken
                    );

                if (trailingChanged)
                {
                    SyntaxToken current = replacements.TryGetValue(preceding, out SyntaxToken replacement) ? replacement : preceding;
                    replacements[preceding] = current.WithTrailingTrivia(trailing);
                }

                if (leadingChanged)
                {
                    SyntaxToken current = replacements.TryGetValue(following, out SyntaxToken replacement) ? replacement : following;
                    replacements[following] = current.WithLeadingTrivia(leading);
                }
            }
        }

        /// <summary>
        /// Checks for child syntax or a brace-adjacent multiline-trivia trigger that requires body placement.
        /// A compact single-line comment alone is not sufficient; this is not a search for every comment.
        /// </summary>
        /// <example>
        /// <code>
        /// class C { void M() { return; } } // true: a direct statement
        /// class C { void M() { } }         // false: no child or multiline trivia
        /// </code>
        /// </example>
        internal bool HasChildrenOrComments(CancellationToken cancellationToken) =>
            body.ChildNodes().Any()
            || body.OpenBraceToken.AsSyntaxNodeOrToken().HasMultilineTrailingTrivia(cancellationToken)
            || body.CloseBraceToken.AsSyntaxNodeOrToken().HasMultilineLeadingTrivia(cancellationToken);

        /// <summary>
        /// Applies the block-owned leading-trivia side of its boundary with the preceding token.
        /// The parent applies the preceding token's trailing-trivia result; block internals are unchanged.
        /// </summary>
        /// <example>
        /// With four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M()
        /// { }
        /// }
        /// // After (Changed = true):
        /// class C
        /// {
        ///     void M()
        ///     { }
        /// }
        /// </code>
        /// </example>
        internal (BlockSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint indentCount,
            bool newLineRequired,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (_, _, SyntaxTriviaList leadingTrivia, bool changed) =
                body.OpenBraceToken.GetPreviousToken().ReformatBoundaryTrivia(
                    body,
                    options,
                    indentCount,
                    newLineRequired,
                    newLine,
                    cancellationToken
                );

            return changed ? (body.WithLeadingTrivia(leadingTrivia), true) : (body, false);
        }
    }
}
