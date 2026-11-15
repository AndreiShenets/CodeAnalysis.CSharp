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
            if (initializer is null || node.ContainsDiagnostics)
            {
                return (node, false);
            }

            SyntaxToken opener = initializer.OpenBraceToken;
            SyntaxToken previous = opener.GetPreviousToken();

            bool separated = !previous.Span.ConnectsOnTheSameLineWith(opener.Span, node.SyntaxTree, cancellationToken);

            bool headerMultiline =
                TextSpan.FromBounds(node.SpanStart, previous.Span.End).IsMultiline(node.SyntaxTree, cancellationToken);

            if (!separated && !headerMultiline && !willBeMultiline)
            {
                return (node, false);
            }

            return node.ReformatBoundaries(
                [previous, initializer],
                BoundaryLayout.Structural(indentCount, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>
        /// Formats the only owned boundary of an array-creation or <c>with</c> host: its initializer's
        /// <c>{</c> placement at the host baseline. See <see cref="ReformatInitializerPlacement"/>.
        /// </summary>
        /// <example>At host baseline 2:
        /// <code>
        /// // Before:
        ///         new int[] {
        ///             1
        ///         }
        /// // After:
        ///         new int[]
        ///         {
        ///             1
        ///         }
        /// </code></example>
        internal (TNode Node, bool Changed) ReformatInitializerHost(
            InitializerExpressionSyntax? initializer,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatInitializerPlacement(
                initializer,
                indentationWalker.GetIndentCount(node),
                initializer?.WillBeMultiline(options, indentationWalker, cancellationToken) ?? false,
                options,
                newLine,
                cancellationToken
            );
    }
}
