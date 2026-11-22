using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class AwaitExpressionSyntaxExtensions
{
    extension(AwaitExpressionSyntax node)
    {
        /// <summary>
        /// Joins a whitespace-only <c>await</c>/operand break with one space. Protective trivia keeps the operand
        /// separated, starting at the await's baseline + 1 with structural gaps removed. An inline operand keeps
        /// its spacing and inherits the await's baseline, adding no level. No width-driven break is selected:
        /// <c>await</c> leads its operand. The containing owner places <c>await</c>; the operand keeps its interior.
        /// </summary>
        /// <example>At baseline 2 with default options:
        /// <code>
        /// // Before:
        ///         await
        ///
        ///                 t;
        /// // After:
        ///         await t;
        /// // Before:
        ///         return await // value
        ///         t;
        /// // After (the comment protects the separation):
        ///         return await // value
        ///             t;
        /// </code></example>
        internal (AwaitExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            SyntaxToken awaitKeyword = node.AwaitKeyword;
            SyntaxToken operandStart = node.Expression.GetFirstToken();

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                awaitKeyword.JoinWhitespaceOnlyBoundary(
                    node.Expression,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            AwaitExpressionSyntax result = node;

            if (joined)
            {
                result =
                    node.ReplaceTokens(
                        [awaitKeyword, operandStart],
                        (original, _) =>
                            original == awaitKeyword
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    );
            }

            (result, bool operandChanged) =
                result.ReformatBoundaries(
                    [result.AwaitKeyword, result.Expression],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, joined || operandChanged);
        }

        /// <summary>
        /// Predicts whether this await will be multiline after formatting: protective trivia keeps its operand
        /// separated, or the operand will be multiline through its own formatting. A whitespace-only break joins.
        /// </summary>
        /// <example>
        /// <c>await t</c> and a whitespace-separated <c>await</c> / <c>t</c>: false. <c>await // keep</c> /
        /// <c>t</c>: true.
        /// </example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            bool separated =
                !node.AwaitKeyword.Span.ConnectsOnTheSameLineWith(
                    node.Expression.GetFirstToken().Span,
                    node.SyntaxTree,
                    cancellationToken
                );

            (_, _, bool joinable) =
                node.AwaitKeyword.JoinWhitespaceOnlyBoundary(
                    node.Expression,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            return (separated && !joinable)
                || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken);
        }
    }

    extension(AwaitExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this await expression's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// await  t
        /// // After:
        /// await t
        /// ]]></code></example>
        internal (AwaitExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this await expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.AwaitKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}
