using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class AnonymousObjectMemberDeclaratorSyntaxExtensions
{
    extension(AnonymousObjectMemberDeclaratorSyntax node)
    {
        /// <summary>
        /// Moves only an inline expression's start below its name/equals prefix when the current line exceeds
        /// the maximum width, one level beyond the member's structural start.
        /// The name/equals interior, the expression's interior and an already-separated expression stay unchanged.
        /// Members without a name/equals prefix have no owned boundary.
        /// </summary>
        /// <example>At member baseline 3 and max_line_length = 45:
        /// <code>
        /// // Before:
        ///             Name = "A deliberately long value"
        /// // After:
        ///             Name =
        ///                 "A deliberately long value"
        /// </code></example>
        internal (AnonymousObjectMemberDeclaratorSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.NameEquals is not { } nameEquals
                || !nameEquals.Span.ConnectsOnTheSameLineWith(node.Expression.Span, node.SyntaxTree, cancellationToken)
                || !indentationWalker.IsMaxLineLengthExceeded(node, node, options)
            )
            {
                return (node, false);
            }

            return node.ReformatBoundaries(
                [nameEquals, node.Expression],
                BoundaryLayout.Structural(indentationWalker.GetIndentCount(node) + 1, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );
        }
    }
}
