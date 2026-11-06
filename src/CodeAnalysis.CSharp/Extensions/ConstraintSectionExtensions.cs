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
        /// Normalizes required clause starts as one section after the supplied header component, without a width fallback.
        /// Owns only header/where and sibling/where boundaries, preserving interiors and the final exterior edge.
        /// The caller applies eligible clause joins first and supplies the declaration-name baseline plus one.
        /// A supplied header parameter list is classified as it will be after its own empty-interior join.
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
            FormattingOptions options,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken,
            ParameterListSyntax? emptyJoinList = null
        )
        {
            if (clauses.Count == 0)
            {
                return (node, false);
            }

            bool expanded =
                clauses.Count > 2
                || TextSpan.FromBounds(firstHeaderToken.SpanStart, precedingHeader.Span.End)
                    .IsMultilineAfterEmptyJoin(emptyJoinList, node.SyntaxTree, cancellationToken)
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

        /// <summary>
        /// Expands an inline section only when its current declaration-bounded line exceeds the width limit.
        /// The caller completes required normalization and earlier host width steps, then supplies the section baseline.
        /// Changes only clause starts; the caller reconciles host structure before visiting clause interiors.
        /// Already-separated sections retain their placement and leave remaining width pressure to their clauses.
        /// </summary>
        /// <example>At max_line_length = 30, section level 1, with default indentation:
        /// <code><![CDATA[
        /// // Before:
        /// record R<T, U> where T : class where U : class;
        /// // After (section starts only):
        /// record R<T, U>
        ///     where T : class
        ///     where U : class;
        /// // Before (the inline section fits):
        /// record R<T> where T : class;
        /// // After (unchanged):
        /// record R<T> where T : class;
        /// ]]></code></example>
        internal (TNode Node, bool Changed) ReformatConstraintSectionForWidth(
            SyntaxList<TypeParameterConstraintClauseSyntax> clauses,
            uint sectionIndentCount,
            FormattingOptions options,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (clauses.Count == 0)
            {
                return (node, false);
            }

            SyntaxToken firstWhere = clauses[0].WhereKeyword;
            SyntaxToken preceding = firstWhere.GetPreviousToken();
            if (!preceding.Span.ConnectsOnTheSameLineWith(firstWhere.Span, node.SyntaxTree, cancellationToken)
                || !node.IsMaxLineLengthExceeded(options, firstWhere, cancellationToken)
            )
            {
                return (node, false);
            }

            return node.ReformatBoundaries(
                [preceding, .. clauses],
                BoundaryLayout.Structural(sectionIndentCount, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );
        }
    }
}
