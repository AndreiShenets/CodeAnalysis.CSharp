using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class LocalFunctionStatementSyntaxExtensions
{
    extension(LocalFunctionStatementSyntax node)
    {
        /// <summary>
        /// Places the whole attribute sequence at the statement baseline, including the declaration-multiline trigger.
        /// Observes the header-through-terminator span; changes only exterior attribute boundaries.
        /// Attribute interiors, grouping, other header boundaries, and body placement remain unchanged.
        /// </summary>
        /// <example>
        /// Four-space indentation and indentCount = 2; the containing block has placed the statement:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M()
        ///     {
        ///         [System.Obsolete] void Local()
        ///         { }
        ///     }
        /// }
        /// // After:
        /// class C
        /// {
        ///     void M()
        ///     {
        ///         [System.Obsolete]
        ///         void Local()
        ///         { }
        ///     }
        /// }
        /// </code>
        /// </example>
        internal (LocalFunctionStatementSyntax Node, bool Changed) ReformatAttributePlacement(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.AttributeLists.Count == 0)
            {
                return (node, false);
            }

            SyntaxToken firstHeader = node.Modifiers.Count > 0 ? node.Modifiers[0] : node.ReturnType.GetFirstToken();
            return node.ReformatAttributeSequence(
                options,
                indentCount,
                newLine,
                cancellationToken,
                declarationMultiline: 
                    !firstHeader.Span.ConnectsOnTheSameLineWith(
                        node.GetLastToken().Span,
                        node.SyntaxTree,
                        cancellationToken
                    )
            );
        }
    }
}
