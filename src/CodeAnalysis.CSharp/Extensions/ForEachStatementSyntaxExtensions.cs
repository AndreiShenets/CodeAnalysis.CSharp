using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ForEachStatementSyntaxExtensions
{
    extension(ForEachStatementSyntax node)
    {
        /// <summary>
        /// Places the foreach statement's keywords, parentheses, header sections and body using the shared foreach
        /// layout. The iteration variable is its type and name: a whitespace-only break between them joins with one
        /// space, and a name guarded by protective trivia continues its type one level in.
        /// </summary>
        /// <example>With statement level 2 and default options:
        /// <code>
        /// // Before:
        ///         foreach (int
        ///             item in values) continue;
        /// // After (Changed = true):
        ///         foreach (
        ///             int item
        ///             in values
        ///         )
        ///             continue;
        /// </code>
        /// </example>
        internal (ForEachStatementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatForEachLayout(
                current => [current.Type, current.Identifier],
                options,
                indentationWalker,
                newLine,
                cancellationToken
            );
    }
}
