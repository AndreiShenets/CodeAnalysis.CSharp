using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ClassDeclarationSyntaxExtensions
{
    extension(ClassDeclarationSyntax node)
    {
        /// <summary>
        /// Places class constraint starts using the shared section contract and the class-name baseline.
        /// Observes the header span, excluding attributes; preserves base-list, body, and clause interiors.
        /// </summary>
        /// <example>With section baseline 1 and default options:
        /// <code><![CDATA[
        /// // Before:
        /// class C<T>
        /// where T : class { }
        /// // After:
        /// class C<T>
        ///     where T : class { }
        /// ]]></code></example>
        internal (ClassDeclarationSyntax Node, bool Changed) ReformatConstraintSection(
            FormattingOptions options,
            uint sectionIndentCount,
            bool expandForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatConstraintSection(
                node.ConstraintClauses,
                node.Modifiers.Count > 0 ? node.Modifiers[0] : node.Keyword,
                node.BaseList?.AsSyntaxNodeOrToken()
                    ?? node.ParameterList?.AsSyntaxNodeOrToken()
                    ?? node.TypeParameterList?.AsSyntaxNodeOrToken()
                    ?? node.Identifier,
                sectionIndentCount,
                expandForWidth,
                options,
                newLine,
                cancellationToken
            );
    }
}
