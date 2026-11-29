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
        /// Normalizes block-owned boundaries, then applies the permitted closing-brace width break
        /// to a compact comment-only interior. The host supplies the structural baseline and owns
        /// opening-brace placement; direct statement interiors and exterior trivia remain unchanged.
        /// </summary>
        /// <example>With baseline 1, four-space indentation and max_line_length = 33:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     C()
        ///     { /* 12345678901234567890 */ }
        /// }
        /// // After:
        /// class C
        /// {
        ///     C()
        ///     { /* 12345678901234567890 */
        ///     }
        /// }
        /// </code>
        /// A fitting comment-only interior or any compact comment-free empty interior stays inline.
        /// </example>
        internal (BlockSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(body);

            (BlockSyntax result, bool normalized) =
                body.ReformatInterior(options, indentationWalker, indentCount, newLine, cancellationToken);

            bool widthChanged = false;

            if (result.IsCompactCommentOnly(cancellationToken)
                && result.IsMaxLineLengthExceeded(options, result.OpenBraceToken, cancellationToken)
            )
            {
                (result, widthChanged) =
                    result.ReformatInterior(options, indentationWalker, indentCount, newLine, cancellationToken, expandForWidth: true);
            }

            return (result, normalized || widthChanged);
        }

        /// <summary>
        /// Predicts whether this block will be multiline after its own layout: it has statements, already spans
        /// several lines, or is a compact comment-only block whose line exceeds width. Read-only.
        /// </summary>
        /// <example><code>
        /// { return 0; }   // true: statements expand
        /// { }             // false
        /// </code></example>
        internal bool WillBeMultiline(FormattingOptions options, CancellationToken cancellationToken) =>
            body.Statements.Count > 0
            || !body.OpenBraceToken.Span.ConnectsOnTheSameLineWith(body.CloseBraceToken.Span, body.SyntaxTree, cancellationToken)
            || (
                body.IsCompactCommentOnly(cancellationToken)
                && body.IsMaxLineLengthExceeded(options, body.OpenBraceToken, cancellationToken)
            );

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
        private bool IsCompactCommentOnly(CancellationToken cancellationToken) =>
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
        /// Preserves block-start placement, statement interiors, and larger inter-statement gaps;
        /// requires a blank line between adjacent statements when either statement is multiline.
        /// </summary>
        /// <remarks>
        /// The supplied baseline places statements and standalone comments one level inside the block.
        /// <paramref name="expandForWidth"/>
        /// requests a closing-brace break. The caller visits supported descendants separately.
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
        private (BlockSyntax Node, bool Changed) ReformatInterior(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken,
            bool expandForWidth = false
        )
        {
            bool expanded =
                expandForWidth
                || body.Statements.Count > 0
                || !body.OpenBraceToken.Span.ConnectsOnTheSameLineWith(body.CloseBraceToken.Span, body.SyntaxTree, cancellationToken);

            // Both sides of each direct boundary belong to the block. Collect against one snapshot
            // so a one-token statement can receive independent leading and trailing edits.
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];
            SyntaxToken previous = body.OpenBraceToken;
            StatementSyntax? previousStatement = null;

            foreach (StatementSyntax statement in body.Statements)
            {
                SyntaxToken first = statement.GetFirstToken();
                uint statementIndent = statement.GetStartIndent(indentCount + 1);

                BoundaryLayout layout =
                    previous == body.OpenBraceToken
                        ? BoundaryLayout.BlockStart(indentCount: statementIndent)
                        : BoundaryLayout.BetweenStatements(indentCount: statementIndent);

                bool blankLineRequired =
                    previousStatement is not null
                    && (
                        previousStatement.StaysMultiline(options, indentationWalker, cancellationToken)
                        || statement.StaysMultiline(options, indentationWalker, cancellationToken)
                    );

                NormalizeBoundary(previous, first, layout, blankLineRequired);
                previous = statement.GetLastToken();
                previousStatement = statement;
            }

            uint closingIndent = indentCount;
            uint commentIndent = indentCount + 1;

            BoundaryLayout closingLayout =
                body.Statements.Count == 0
                    ? BoundaryLayout.EmptyBlock(codeIndent: closingIndent, commentIndent: commentIndent, breakRequired: expanded)
                    : BoundaryLayout.BlockEnd(codeIndent: closingIndent, commentIndent: commentIndent);

            NormalizeBoundary(previous, body.CloseBraceToken, closingLayout);

            return replacements.Count == 0
                ? (body, false)
                : (body.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);

            // Collects both sides of one block-owned boundary using its selected layout and resolved indentation.
            // The layout distinguishes brace-edge trimming from inter-statement grouping preservation.
            // Adjacent multiline statements additionally select the shared minimum-gap operation.
            // Merges into captured replacements so editing one side of a token retains earlier edits to its other side.
            // With BlockStart(indentCount: 2) and four-space indentation, for the { / return boundary only:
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
            void NormalizeBoundary(
                SyntaxToken preceding,
                SyntaxToken following,
                BoundaryLayout layout,
                bool blankLineRequired = false
            )
            {
                (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                    preceding.ReformatBoundaryTrivia(
                        following,
                        layout,
                        options,
                        newLine,
                        cancellationToken
                    );

                if (blankLineRequired)
                {
                    (SyntaxTriviaList spacedTrailing, SyntaxTriviaList spacedLeading) =
                        preceding.WithTrailingTrivia(trailing).EnsureBoundaryBlankLines(
                            following.WithLeadingTrivia(leading),
                            newLine,
                            cancellationToken
                        );

                    trailingChanged |= spacedTrailing.Count != trailing.Count;
                    leadingChanged |= spacedLeading.Count != leading.Count;
                    trailing = spacedTrailing;
                    leading = spacedLeading;
                }

                if (trailingChanged)
                {
                    SyntaxToken current =
                        replacements.TryGetValue(preceding, out SyntaxToken replacement) ? replacement : preceding;

                    replacements[preceding] = current.WithTrailingTrivia(trailing);
                }

                if (leadingChanged)
                {
                    SyntaxToken current =
                        replacements.TryGetValue(following, out SyntaxToken replacement) ? replacement : following;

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
                    BoundaryLayout.Structural(indentCount: indentCount, breakRequired: newLineRequired),
                    options,
                    newLine,
                    cancellationToken
                );

            return changed ? (body.WithLeadingTrivia(leadingTrivia), true) : (body, false);
        }
    }

    extension(BlockSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this block's own parts to the separators of Roslyn's default C# formatter.
        /// Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// {  System.GC.KeepAlive(this);  ;  return;  }
        /// // After:
        /// { System.GC.KeepAlive(this); ; return; }
        /// ]]></code></example>
        internal (BlockSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this block's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                // An empty statement follows a brace with no space: {; }, { { }; }.
                _ when right.IsKind(SyntaxKind.EmptyStatement)
                    && left.LastToken().Kind() is SyntaxKind.OpenBraceToken or SyntaxKind.CloseBraceToken =>
                    InlineSeparator.None,
                _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
                _ when left.IsIn(node.Statements) && right.IsIn(node.Statements) => InlineSeparator.Space,
                _ when right.Is(node.CloseBraceToken) => InlineSeparator.Space,
                _ => null
            };
    }
}
