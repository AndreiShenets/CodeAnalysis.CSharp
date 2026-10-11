using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ArgumentListSyntaxExtensions
{
    extension(ArgumentListSyntax node)
    {
        /// <summary>Normalizes argument, comma and closer boundaries using the host-established opener baseline.</summary>
        /// <remarks>Applies in every host. Preserves opener placement, argument interiors and standalone commas.
        /// Empty lists retain their authored shape; nonempty lists expand for multiline shape or requested width.</remarks>
        /// <example>At opener level 2 with four spaces:
        /// <code>
        /// // Before:
        ///         : base(
        /// first, second)
        /// // After:
        ///         : base(
        ///             first,
        ///             second
        ///         )
        /// </code></example>
        internal (ArgumentListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint indentCount,
            bool expandForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.ContainsDiagnostics)
            {
                return (node, false);
            }

            bool expanded =
                !node.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                    node.CloseParenToken.Span,
                    node.SyntaxTree,
                    cancellationToken
                )
                || (expandForWidth && node.Arguments.Count > 0);

            return node.ReformatSeparatedListBoundaries(
                node.OpenParenToken,
                node.Arguments.GetWithSeparators(),
                node.CloseParenToken,
                options,
                indentCount,
                expanded,
                newLine,
                cancellationToken
            );
        }
    }
}
