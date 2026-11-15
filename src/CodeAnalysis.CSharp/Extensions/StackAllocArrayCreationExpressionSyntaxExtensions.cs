using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class StackAllocArrayCreationExpressionSyntaxExtensions
{
    extension(StackAllocArrayCreationExpressionSyntax node)
    {
        /// <summary>
        /// Formats the only owned boundary: the initializer's <c>{</c> placement at the stackalloc baseline.
        /// The element type and initializer interior stay with their owners.
        /// </summary>
        /// <example>At baseline 2:
        /// <code>
        /// // Before:
        ///         stackalloc int[] {
        ///             1
        ///         }
        /// // After:
        ///         stackalloc int[]
        ///         {
        ///             1
        ///         }
        /// // Before and after (unchanged):
        ///         stackalloc int[] { 1, 2 }
        /// </code></example>
        internal (StackAllocArrayCreationExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatInitializerHost(node.Initializer, options, indentationWalker, newLine, cancellationToken);

        /// <summary>
        /// Predicts whether this creation will be multiline after formatting: it already spans lines, or its
        /// initializer will. Read-only.
        /// </summary>
        /// <example><c>stackalloc int[] { 1, 2 }</c> returns false at default width.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.HasMultilineSpan(cancellationToken)
            || (node.Initializer?.WillBeMultiline(options, indentationWalker, cancellationToken) ?? false);
    }
}
