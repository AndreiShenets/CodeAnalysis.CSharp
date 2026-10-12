using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ExtensionBlockDeclarationSyntaxExtensions
{
    extension(ExtensionBlockDeclarationSyntax node)
    {
        /// <summary>
        /// Places constraint starts using the extension declaration's baseline, not either list's closing line.
        /// Preserves clause interiors, the final exterior boundary, and all other extension boundaries.
        /// The caller applies clause-owned joins before classifying the section.
        /// </summary>
        /// <example>At declaration level 1 with default options:
        /// <code><![CDATA[
        /// // Before:
        ///     extension<T>(T value)
        /// where T : class  { }
        /// // After (section boundary only):
        ///     extension<T>(T value)
        ///         where T : class  { }
        /// ]]></code></example>
        internal (ExtensionBlockDeclarationSyntax Node, bool Changed) ReformatConstraintSection(
            FormattingOptions options,
            uint indentCount,
            bool expandForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatConstraintSection(
                node.ConstraintClauses,
                node.GetFirstToken(),
                node.ParameterList?.AsSyntaxNodeOrToken()
                    ?? node.TypeParameterList?.AsSyntaxNodeOrToken()
                    ?? node.GetFirstToken(),
                indentCount + 1,
                expandForWidth,
                options,
                newLine,
                cancellationToken
            );
    }
}
