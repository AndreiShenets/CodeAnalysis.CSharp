using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ImplicitStackAllocArrayCreationExpressionSyntaxExtensions
{
    extension(ImplicitStackAllocArrayCreationExpressionSyntax node)
    {
        /// <summary>
        /// Formats the only owned boundary: the initializer's <c>{</c> placement at the stackalloc baseline.
        /// The brackets and initializer interior stay with their owners.
        /// </summary>
        /// <example>At baseline 2:
        /// <code>
        /// // Before:
        ///         stackalloc[] {
        ///             1
        ///         }
        /// // After:
        ///         stackalloc[]
        ///         {
        ///             1
        ///         }
        /// // Before and after (unchanged):
        ///         stackalloc[] { 1, 2 }
        /// </code></example>
        internal (ImplicitStackAllocArrayCreationExpressionSyntax Node, bool Changed) ReformatLayout(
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
        /// <example><c>stackalloc[] { 1, 2 }</c> returns false at default width.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.HasMultilineSpan(cancellationToken)
            || node.Initializer.WillBeMultiline(options, indentationWalker, cancellationToken);
    }
}
