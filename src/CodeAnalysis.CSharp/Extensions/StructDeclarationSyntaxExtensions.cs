using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class StructDeclarationSyntaxExtensions
{
    extension(StructDeclarationSyntax node)
    {
        /// <summary>
        /// Places the struct's constraint section from its name baseline through the shared section operation.
        /// Changes only header/where and sibling/where boundaries; other header/body layout and clause interiors stay owned elsewhere.
        /// </summary>
        /// <example>With default options and name baseline zero:
        /// <code><![CDATA[
        /// // Before:
        /// struct S<T>
        /// where T : class { }
        /// // After:
        /// struct S<T>
        ///     where T : class { }
        /// ]]></code></example>
        internal (StructDeclarationSyntax Node, bool Changed) ReformatConstraintPlacement(
            FormattingOptions options,
            uint nameIndentCount,
            bool expandForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatConstraintSection(
                node.ConstraintClauses,
                firstHeaderToken:
                    node.Modifiers.Count > 0
                        ? node.Modifiers[0]
                        : node.Keyword,
                precedingHeader:
                    node.BaseList
                        ?? (SyntaxNode?)node.ParameterList
                        ?? node.TypeParameterList
                        ?? (SyntaxNodeOrToken)node.Identifier,
                nameIndentCount + 1,
                expandForWidth,
                options,
                newLine,
                cancellationToken
            );
    }
}
