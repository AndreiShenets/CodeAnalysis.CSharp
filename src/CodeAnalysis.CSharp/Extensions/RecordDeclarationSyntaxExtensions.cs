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
        /// Places record constraint starts using the shared section contract and the supplied name baseline.
        /// Preserves other header boundaries, clause interiors, members, and final-clause exterior trivia.
        /// The caller settles clause-owned joins before this operation.
        /// </summary>
        /// <example>With name baseline 0 and default options:
        /// <code><![CDATA[
        /// // Before:
        /// record struct R<T>
        /// where T : class;
        /// // After:
        /// record struct R<T>
        ///     where T : class;
        /// ]]></code></example>
        internal (RecordDeclarationSyntax Node, bool Changed) ReformatConstraintSection(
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
                    (SyntaxNode?)node.BaseList
                        ?? (SyntaxNode?)node.ParameterList
                        ?? (SyntaxNode?)node.TypeParameterList
                        ?? (SyntaxNodeOrToken)node.Identifier,
                nameIndentCount + 1,
                expandForWidth,
                options,
                newLine,
                cancellationToken
            );
    }
}
