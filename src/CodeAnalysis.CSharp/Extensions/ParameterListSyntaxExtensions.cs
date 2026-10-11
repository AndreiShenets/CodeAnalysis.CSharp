using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ParameterListSyntaxExtensions
{
    extension(ParameterListSyntax node)
    {
        /// <summary>
        /// Normalizes parameter, comma, and closing-parenthesis boundaries using the opener's supplied baseline.
        /// Expands a nonempty list when its parentheses span lines or the caller requests width expansion.
        /// </summary>
        /// <remarks>
        /// Preserves opener placement, parameter interiors, inline spacing, and authored standalone commas.
        /// Empty lists retain their compact or multiline shape; syntax containing diagnostics is returned unchanged.
        /// </remarks>
        /// <example>
        /// Four-space indentation, <c>indentCount = 1</c>, and <c>expandForWidth = true</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M(int first, int second) { }
        /// }
        /// // After replacing the list (Changed = true; body placement belongs to the method):
        /// class C
        /// {
        ///     void M(
        ///         int first,
        ///         int second
        ///     ) { }
        /// }
        /// </code>
        /// </example>
        internal (ParameterListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint indentCount,
            bool expandForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.ContainsDiagnostics)
            {
                return (node, false);
            }

            bool expanded =
                !node.OpenParenToken.Span.ConnectsOnTheSameLineWith(node.CloseParenToken.Span, node.SyntaxTree, cancellationToken)
                || (expandForWidth && node.Parameters.Count > 0);

            return node.ReformatSeparatedListBoundaries(
                node.OpenParenToken,
                node.Parameters.GetWithSeparators(),
                node.CloseParenToken,
                options,
                indentCount,
                expanded,
                newLine,
                cancellationToken
            );
        }
    }
}
