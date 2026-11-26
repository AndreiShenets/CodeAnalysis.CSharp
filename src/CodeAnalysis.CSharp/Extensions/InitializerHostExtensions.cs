using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class InitializerHostExtensions
{
    extension<TNode>(TNode node) where TNode : ExpressionSyntax
    {
        /// <summary>
        /// Places a creation or <c>with</c> body initializer's <c>{</c> on its own line at the host baseline when
        /// the initializer is or will be multiline, the header before <c>{</c> spans lines, or <c>{</c> already
        /// starts its own line. Gaps are removed and comments keep their attachment; otherwise an inline
        /// <c>{</c> stays. The initializer interior stays with its owner.
        /// </summary>
        /// <remarks>
        /// The initializer must belong to this snapshot. Callers predict <paramref name="willBeMultiline"/> on the
        /// original initializer, before detached header edits.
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
        /// Tests whether the host places its body initializer's <c>{</c> on its own line because of the current
        /// layout alone: <c>{</c> already starts its own line, or the header before it spans lines. Read-only.
        /// </summary>
        /// <example>
        /// <c>new int[⏎] { 1 }</c> and <c>new P⏎{ A = 1 }</c> return true; <c>new P(1) { A = 1 }</c> returns false.
        /// </example>
        internal bool PlacesInitializerBelowHeader(InitializerExpressionSyntax initializer, CancellationToken cancellationToken)
        {
            SyntaxToken previous = initializer.OpenBraceToken.GetPreviousToken();

            return !previous.Span.ConnectsOnTheSameLineWith(initializer.OpenBraceToken.Span, node.SyntaxTree, cancellationToken)
                || TextSpan.FromBounds(node.SpanStart, previous.Span.End).IsMultiline(node.SyntaxTree, cancellationToken);
        }
    }
}
