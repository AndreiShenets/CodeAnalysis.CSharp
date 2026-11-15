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
        /// Formats the only owned boundary: the initializer's <c>{</c> placement at the creation baseline.
        /// The rank brackets and initializer interior stay with their owners.
        /// </summary>
        /// <example>At baseline 2:
        /// <code>
        /// // Before:
        ///         new[] {
        ///             1
        ///         }
        /// // After:
        ///         new[]
        ///         {
        ///             1
        ///         }
        /// // Before and after (unchanged):
        ///         new[] { 1, 2 }
        /// </code></example>
        internal (ImplicitArrayCreationExpressionSyntax Node, bool Changed) ReformatLayout(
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
        /// <example><c>new[] { 1, 2 }</c> returns false at default width.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.HasMultilineSpan(cancellationToken)
            || node.Initializer.WillBeMultiline(options, indentationWalker, cancellationToken);
    }
}
