using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class InterfaceDeclarationSyntaxExtensions
{
    extension(InterfaceDeclarationSyntax node)
    {
        /// <summary>
        /// Places interface clause starts using the name's structural baseline. Observes the header span,
        /// including an inherited-interface list, without editing its interior or the final clause's exterior.
        /// The caller applies clause-owned joins before requesting placement.
        /// </summary>
        /// <example>With name baseline 0 and default options:
        /// <code><![CDATA[
        /// // Before:
        /// interface I<T>
        /// where T : class { }
        /// // After:
        /// interface I<T>
        ///     where T : class { }
        /// ]]></code></example>
        internal (InterfaceDeclarationSyntax Node, bool Changed) ReformatConstraintSection(
            FormattingOptions options,
            uint nameIndentCount,
            bool expandForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatConstraintSection(
                node.ConstraintClauses,
                node.Modifiers.Count > 0 ? node.Modifiers[0] : node.Keyword,
                node.BaseList?.AsSyntaxNodeOrToken()
                    ?? node.TypeParameterList?.AsSyntaxNodeOrToken()
                    ?? node.Identifier,
                nameIndentCount + 1,
                expandForWidth,
                options,
                newLine,
                cancellationToken
            );
    }
}
