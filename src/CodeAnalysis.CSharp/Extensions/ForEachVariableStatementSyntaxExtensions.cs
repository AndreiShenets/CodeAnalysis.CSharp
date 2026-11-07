using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ForEachVariableStatementSyntaxExtensions
{
    extension(ForEachVariableStatementSyntax node)
    {
        /// <summary>
        /// Places the deconstruction foreach statement's keywords, parentheses, header sections and body using the
        /// shared foreach layout. The iteration variable is one part: only its start is placed, and its
        /// deconstruction interior remains unchanged.
        /// </summary>
        /// <example>With statement level 2 and default options:
        /// <code>
        /// // Before:
        ///         foreach (var (key, value)
        ///             in pairs) continue;
        /// // After (Changed = true):
        ///         foreach (
        ///             var (key, value)
        ///             in pairs
        ///         )
        ///             continue;
        /// </code>
        /// </example>
        internal (ForEachVariableStatementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatForEachLayout(
                current => [current.Variable],
                options,
                indentationWalker,
                newLine,
                cancellationToken
            );
    }
}
