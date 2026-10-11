using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ConstraintSectionExtensions
{
    extension<TNode>(TNode node) where TNode : SyntaxNode
    {
        /// <summary>
        /// Places clause starts as one section after the supplied header component.
        /// Owns only header/where and sibling/where boundaries, preserving interiors and the final exterior edge.
        /// The caller applies eligible clause joins first and supplies the declaration-name baseline plus one.
        /// </summary>
        /// <example>At section level 2 with default options:
        /// <code><![CDATA[
        /// // Before:
        /// class C
        /// {
        ///     void M<T, U>() where T : class,
        /// new() where U : class { }
        /// }
        /// // After (section starts only):
        /// class C
        /// {
        ///     void M<T, U>()
        ///         where T : class,
        /// new()
        ///         where U : class { }
        /// }
        /// ]]></code></example>
        internal (TNode Node, bool Changed) ReformatConstraintSection(
            SyntaxList<TypeParameterConstraintClauseSyntax> clauses,
            SyntaxToken firstHeaderToken,
            SyntaxNodeOrToken precedingHeader,
            uint sectionIndentCount,
            bool expandForWidth,
            FormattingOptions options,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (clauses.Count == 0)
            {
                return (node, false);
            }

            bool expanded =
                expandForWidth
                || clauses.Count > 2
                || TextSpan.FromBounds(firstHeaderToken.SpanStart, precedingHeader.Span.End)
                    .IsMultiline(node.SyntaxTree, cancellationToken)
                || clauses.Any(
                    clause =>
                        clause.Span.IsMultiline(node.SyntaxTree, cancellationToken)
                        || !clause.WhereKeyword
                            .GetPreviousToken()
                            .Span
                            .ConnectsOnTheSameLineWith(
                                clause.WhereKeyword.Span,
                                node.SyntaxTree,
                                cancellationToken
                            )
                );

            return node.ReformatBoundaries(
                [precedingHeader, .. clauses],
                BoundaryLayout.Structural(sectionIndentCount, expanded),
                options,
                newLine,
                cancellationToken
            );
        }
    }
}
