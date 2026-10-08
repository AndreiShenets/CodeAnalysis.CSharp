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
        internal bool IsCompactCommentOnly(CancellationToken cancellationToken) =>
            body.Statements.Count == 0
            && body.OpenBraceToken.Span.ConnectsOnTheSameLineWith(body.CloseBraceToken.Span, body.SyntaxTree, cancellationToken)
            && body.OpenBraceToken.TrailingTrivia.Concat(body.CloseBraceToken.LeadingTrivia)
                .Any(trivia => trivia.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia);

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
                uint followingIndent =
                    next is null
                        ? indentationWalker.GetIndentCount(body.CloseBraceToken)
                        : indentationWalker.GetIndentCount(next);

                NormalizeBoundary(preceding, boundaryStatement.GetFirstToken(), indentationWalker.GetIndentCount(boundaryStatement), true);
                NormalizeBoundary(boundaryStatement.GetLastToken(), following, followingIndent, true);
            }
            else
            {
                SyntaxToken previous = body.OpenBraceToken;
                foreach (StatementSyntax statement in body.Statements)
                {
                    NormalizeBoundary(previous, statement.GetFirstToken(), indentationWalker.GetIndentCount(statement), true);
                    previous = statement.GetLastToken();
                }

                NormalizeBoundary(previous, body.CloseBraceToken, indentationWalker.GetIndentCount(body.CloseBraceToken), expanded);
            }

            return replacements.Count == 0
                ? (body, false)
                : (body.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);

            void NormalizeBoundary(SyntaxToken preceding, SyntaxToken following, uint indentation, bool required)
            {
                (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                    preceding.ReformatBoundaryTrivia(
                        following,
                        options,
                        indentation,
                        required,
                        newLine,
                        cancellationToken,
                        preserveBlankLines: preceding != body.OpenBraceToken && following != body.CloseBraceToken,
                        commentIndentCount: indentationWalker.GetBlockInteriorIndentCount(body),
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

        internal bool HasChildrenOrComments(CancellationToken cancellationToken) =>
            body.ChildNodes().Any()
            || body.OpenBraceToken.AsSyntaxNodeOrToken().HasMultilineTrailingTrivia(cancellationToken)
            || body.CloseBraceToken.AsSyntaxNodeOrToken().HasMultilineLeadingTrivia(cancellationToken);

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
