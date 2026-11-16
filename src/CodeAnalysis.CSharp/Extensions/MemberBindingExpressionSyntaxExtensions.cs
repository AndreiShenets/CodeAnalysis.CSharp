using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class MemberBindingExpressionSyntaxExtensions
{
    extension(MemberBindingExpressionSyntax node)
    {
        /// <summary>
        /// Formats the binding's only owned boundary, between its dot and name. A whitespace-only break joins with
        /// no separator; a protected name stays on its own line at the level of the line holding the dot, with gaps
        /// removed. The conditional access places the binding after <c>?</c>; inline spacing is preserved.
        /// </summary>
        /// <example>With the <c>?.</c> line at level 3:
        /// <code>
        /// // Before:
        ///             items?.
        ///                 FilterBy(value)
        ///             items?. // keep
        ///                     FilterBy(value)
        /// // After:
        ///             items?.FilterBy(value)
        ///             items?. // keep
        ///             FilterBy(value)
        /// </code></example>
        internal (MemberBindingExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatHopName(
                node.OperatorToken,
                node.Name,
                indentationWalker.GetIndentCount(node.Name),
                options,
                newLine,
                cancellationToken
            );
    }
}
