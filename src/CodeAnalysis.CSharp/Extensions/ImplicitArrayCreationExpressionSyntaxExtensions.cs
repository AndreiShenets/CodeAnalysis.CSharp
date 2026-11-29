using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ImplicitArrayCreationExpressionSyntaxExtensions
{
    extension(ImplicitArrayCreationExpressionSyntax node)
    {
        /// <summary>
        /// Formats the <c>new</c> / <c>[</c> boundary, the rank-token boundaries and initializer placement at
        /// creation baseline B. A whitespace-only break joins with no separator; inline spacing stays. A
        /// comment-protected <c>[</c> or <c>,</c> stays at B + 1 and a protected <c>]</c> at B, with gaps removed;
        /// standalone comments before <c>]</c> use B + 1. <c>{</c> then follows
        /// <see cref="InitializerHostExtensions"/> placement, predicted on the original node. The initializer
        /// interior stays with its owner; no width reduction is owned.
        /// </summary>
        /// <example>At baseline 2:
        /// <code>
        /// // Before:
        ///         new
        ///             [] { 1 }
        ///         new[, // keep
        ///         ,] { { { 1 } } }
        ///         new[ // keep
        ///             ] { 1 }
        /// // After:
        ///         new[] { 1 }
        ///         new[, // keep
        ///             ,] { { { 1 } } }
        ///         new[ // keep
        ///         ] { 1 }
        /// // Before and after (unchanged):
        ///         new[] { 1, 2 }
        /// </code></example>
        internal (ImplicitArrayCreationExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            bool initializerMultiline =
                node.Initializer.WillBeMultiline(options, indentationWalker, cancellationToken)
                || node.HasHeaderPartThatWillBeMultiline(node.Initializer, options, indentationWalker, cancellationToken);

            (ImplicitArrayCreationExpressionSyntax result, bool changed) =
                node.ReformatHeaderBoundary(
                    node.NewKeyword,
                    node.OpenBracketToken,
                    default,
                    indentCount + 1,
                    options,
                    newLine,
                    cancellationToken
                );

            for (int index = 1; index <= node.Commas.Count + 1; index++)
            {
                bool closer = index > result.Commas.Count;

                (result, bool tokenChanged) =
                    result.ReformatHeaderBoundary(
                        result.GetRankToken(index - 1),
                        result.GetRankToken(index),
                        default,
                        closer ? indentCount : indentCount + 1,
                        options,
                        newLine,
                        cancellationToken,
                        commentIndentCount: indentCount + 1
                    );

                changed |= tokenChanged;
            }

            (result, bool initializerChanged) =
                result.ReformatInitializerPlacement(
                    result.Initializer,
                    indentCount,
                    initializerMultiline,
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, changed || initializerChanged);
        }

        /// <summary>
        /// Returns the rank token at <paramref name="index"/> in <c>[</c>, commas, <c>]</c> order.
        /// </summary>
        /// <example>For <c>new[,] { { 1 } }</c>: 0 returns <c>[</c>, 1 returns <c>,</c>, 2 returns <c>]</c>.</example>
        private SyntaxToken GetRankToken(int index) =>
            index == 0
                ? node.OpenBracketToken
                : index <= node.Commas.Count
                    ? node.Commas[index - 1]
                    : node.CloseBracketToken;

        /// <summary>
        /// Predicts whether this creation will be multiline after formatting: it already spans lines, or its
        /// initializer will. Read-only.
        /// </summary>
        /// <example><c>new[] { 1, 2 }</c> returns false at default width.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || node.Initializer.WillBeMultiline(options, indentationWalker, cancellationToken);
    }

    extension(ImplicitArrayCreationExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this implicit array creation expression's own parts to the separators of
        /// Roslyn's default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own
        /// owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// new [ , ]  { { 1 } }
        /// // After:
        /// new[,] { { 1 } }
        /// ]]></code></example>
        internal (ImplicitArrayCreationExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this implicit array creation expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.NewKeyword) => InlineSeparator.None,
                _ when left.Is(node.OpenBracketToken) => InlineSeparator.None,
                _ when left.Is(node.CloseBracketToken) => InlineSeparator.Space,
                _ when left.IsIn(node.Commas) => InlineSeparator.None,
                _ => null
            };
    }
}
