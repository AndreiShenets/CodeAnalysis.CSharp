using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SpreadElementSyntaxExtensions
{
    extension(SpreadElementSyntax node)
    {
        /// <summary>
        /// Formats the <c>..</c>/operand boundary. A trivia-free boundary gets one space, and a whitespace-only
        /// break joins with one space. Protective trivia keeps the operand separated, starting at the spread's
        /// baseline + 1 with structural gaps removed. Other inline spacing is kept and the operand inherits the
        /// spread's baseline. No width-driven break is selected: <c>..</c> leads its operand. The collection places
        /// <c>..</c>; the operand keeps its interior.
        /// </summary>
        /// <example>At baseline 3 with default options:
        /// <code>
        /// // Before:
        ///             ..items
        /// // After:
        ///             .. items
        /// // Before:
        ///             ..
        ///
        ///                 items
        /// // After:
        ///             .. items
        /// // Before:
        ///             .. // keep
        ///
        ///             items
        /// // After (the comment protects the separation):
        ///             .. // keep
        ///                 items
        /// // Before and after (unchanged):
        ///             ..   items
        /// </code></example>
        internal (SpreadElementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.ContainsDiagnostics)
            {
                return (node, false);
            }

            uint indentCount = indentationWalker.GetIndentCount(node);

            (SpreadElementSyntax result, bool spaced) = node.SpaceOrJoinOperand(cancellationToken);

            (result, bool operandChanged) =
                result.ReformatBoundaries(
                    [result.OperatorToken, result.Expression],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, spaced || operandChanged);
        }

        /// <summary>
        /// Gives a trivia-free <c>..</c>/operand boundary one space and joins a whitespace-only break with one
        /// space. Other boundaries, including existing inline spacing and comment-guarded breaks, stay.
        /// </summary>
        /// <example>
        /// <code>
        /// ..items          // becomes .. items
        /// ..⏎    items     // becomes .. items
        /// ..   items       // unchanged
        /// .. // keep⏎items // unchanged
        /// </code></example>
        private (SpreadElementSyntax Node, bool Changed) SpaceOrJoinOperand(CancellationToken cancellationToken)
        {
            SyntaxToken operatorToken = node.OperatorToken;
            SyntaxToken operandStart = node.Expression.GetFirstToken();

            if (!operatorToken.HasTrailingTrivia && !operandStart.HasLeadingTrivia)
            {
                return (node.WithOperatorToken(operatorToken.WithTrailingTrivia(SyntaxFactory.Space)), true);
            }

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                operatorToken.JoinWhitespaceOnlyBoundary(
                    node.Expression,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            if (!joined)
            {
                return (node, false);
            }

            SpreadElementSyntax result =
                node.ReplaceTokens(
                    [operatorToken, operandStart],
                    (original, _) =>
                        original == operatorToken
                            ? original.WithTrailingTrivia(trailing)
                            : original.WithLeadingTrivia(leading)
                );

            return (result, true);
        }

        /// <summary>
        /// Predicts whether this spread will be multiline after formatting: protective trivia keeps its operand
        /// separated, or the operand will be multiline through its own formatting. A whitespace-only break joins.
        /// Read-only.
        /// </summary>
        /// <example>
        /// <c>..items</c> and a whitespace-separated <c>..</c> / <c>items</c>: false. <c>.. // keep</c> /
        /// <c>items</c>: true. <c>..M(x =&gt; { return x; })</c>: true, as the operand will become multiline.
        /// </example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            bool separated =
                !node.OperatorToken.Span.ConnectsOnTheSameLineWith(
                    node.Expression.GetFirstToken().Span,
                    node.SyntaxTree,
                    cancellationToken
                );

            (_, _, bool joinable) =
                node.OperatorToken.JoinWhitespaceOnlyBoundary(
                    node.Expression,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            return (separated && !joinable)
                || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken);
        }
    }

    extension(SpreadElementSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this spread element's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// ..  items
        /// // After:
        /// .. items
        /// ]]></code></example>
        internal (SpreadElementSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this spread element's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OperatorToken) => InlineSeparator.Space,
                _ => null
            };
    }
}
