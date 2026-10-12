using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class DelegateDeclarationSyntaxExtensions
{
    extension(DelegateDeclarationSyntax node)
    {
        /// <summary>
        /// Places constraint starts using the name's structural baseline, preserving other header boundaries,
        /// clause interiors, and all trivia after the final clause. The caller settles clause-owned joins first.
        /// </summary>
        /// <example>With default options and nameIndentCount = 0:
        /// <code><![CDATA[
        /// // Before:
        /// delegate void D<T>()
        /// where T : class;
        /// // After:
        /// delegate void D<T>()
        ///     where T : class;
        /// ]]></code></example>
        internal (DelegateDeclarationSyntax Node, bool Changed) ReformatConstraintPlacement(
            FormattingOptions options,
            uint nameIndentCount,
            bool expandForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatConstraintSection(
                node.ConstraintClauses,
                node.Modifiers.Count > 0 ? node.Modifiers[0] : node.DelegateKeyword,
                node.ParameterList,
                nameIndentCount + 1,
                expandForWidth,
                options,
                newLine,
                cancellationToken
            );
    }
}
