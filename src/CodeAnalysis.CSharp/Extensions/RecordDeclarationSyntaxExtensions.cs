using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class RecordDeclarationSyntaxExtensions
{
    extension(RecordDeclarationSyntax node)
    {
        /// <summary>
        /// Places record-class clause starts after the last direct header component, one level beyond the name.
        /// Preserves all other header boundaries, clause interiors, and final-clause exterior trivia.
        /// The caller applies clause-owned joins before classification.
        /// </summary>
        /// <example>With default options and name baseline zero:
        /// <code><![CDATA[
        /// // Before:
        /// record C<T>
        /// where T : class;
        /// // After:
        /// record C<T>
        ///     where T : class;
        /// ]]></code></example>
        internal (RecordDeclarationSyntax Node, bool Changed) ReformatConstraintPlacement(
            FormattingOptions options,
            uint nameIndentCount,
            bool expandForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken firstHeader = node.Modifiers.Count > 0 ? node.Modifiers[0] : node.Keyword;
            SyntaxNodeOrToken precedingHeader =
                node.BaseList?.AsSyntaxNodeOrToken()
                ?? node.ParameterList?.AsSyntaxNodeOrToken()
                ?? node.TypeParameterList?.AsSyntaxNodeOrToken()
                ?? node.Identifier;

            return node.ReformatConstraintSection(
                node.ConstraintClauses,
                firstHeader,
                precedingHeader,
                nameIndentCount + 1,
                expandForWidth,
                options,
                newLine,
                cancellationToken
            );
        }
    }
}
