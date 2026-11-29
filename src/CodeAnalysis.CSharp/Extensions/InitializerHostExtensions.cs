using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class InitializerHostExtensions
{
    extension<TNode>(TNode node) where TNode : ExpressionSyntax
    {
        /// <summary>
        /// Places a creation or <c>with</c> body initializer's <c>{</c> on its own line at the host baseline when
        /// the initializer or a header part will be multiline, a break separates the header's own parts, or
        /// <c>{</c> already starts its own line. Gaps are removed and comments keep their attachment; otherwise an inline
        /// <c>{</c> stays. The initializer interior stays with its owner.
        /// </summary>
        /// <remarks>
        /// The initializer must belong to this snapshot. Callers predict <paramref name="willBeMultiline"/> on the
        /// original host, before detached header edits: the initializer will be multiline, or
        /// <see cref="HasHeaderPartThatWillBeMultiline"/>.
        /// </remarks>
        /// <example>At host baseline 2:
        /// <code>
        /// // Before:
        ///         new P(
        ///             1
        ///         ) { }
        /// // After:
        ///         new P(
        ///             1
        ///         )
        ///         { }
        /// // Before and after (unchanged):
        ///         new P(1) { A = 1 }
        /// </code></example>
        internal (TNode Node, bool Changed) ReformatInitializerPlacement(
            InitializerExpressionSyntax? initializer,
            uint indentCount,
            bool willBeMultiline,
            FormattingOptions options,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (initializer is null)
            {
                return (node, false);
            }

            if (!willBeMultiline && !node.PlacesInitializerBelowHeader(initializer, cancellationToken))
            {
                return (node, false);
            }

            return node.ReformatBoundaries(
                [initializer.OpenBraceToken.GetPreviousToken(), initializer],
                BoundaryLayout.Structural(indentCount, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>
        /// Tests whether the host places its body initializer's <c>{</c> on its own line because of its own current
        /// layout alone: <c>{</c> already starts its own line, or a break separates two of the header's own parts.
        /// A break inside a header part belongs to the part's owner and does not count. Read-only.
        /// </summary>
        /// <example>
        /// <c>new⏎int[] { 1 }</c> and <c>new P⏎{ A = 1 }</c> return true; <c>new int⏎[] { 1 }</c> and
        /// <c>new P(1) { A = 1 }</c> return false.
        /// </example>
        internal bool PlacesInitializerBelowHeader(InitializerExpressionSyntax initializer, CancellationToken cancellationToken)
        {
            SyntaxToken previous = initializer.OpenBraceToken.GetPreviousToken();

            return !previous.Span.ConnectsOnTheSameLineWith(initializer.OpenBraceToken.Span, node.SyntaxTree, cancellationToken)
                || node.HasBreakBetweenDirectParts(node.GetFirstToken(), previous, cancellationToken);
        }

        /// <summary>
        /// Predicts whether a part of the header before the body initializer's <c>{</c> will be multiline after its
        /// own formatting, so the host places <c>{</c> below it. A break the part's owner will join does not count.
        /// Call on the original host; read-only.
        /// </summary>
        /// <example>
        /// <c>new int⏎[] { 1 }</c> returns false: the rank break joins. <c>new P(⏎1⏎) { }</c> returns true.
        /// </example>
        internal bool HasHeaderPartThatWillBeMultiline(
            InitializerExpressionSyntax? initializer,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            initializer is not null
            && node.HasPartThatWillBeMultiline(
                node.GetFirstToken(),
                initializer.OpenBraceToken.GetPreviousToken(),
                options,
                indentationWalker,
                cancellationToken
            );
    }
}
