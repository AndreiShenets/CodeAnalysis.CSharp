using System.Collections.Generic;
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
                        clause.WillBeMultiline(options, cancellationToken)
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
        /// Expands an inline section only when its current declaration-bounded line exceeds the width limit, or when its
        /// line code, excluding indentation, exceeds the 50-character declaration placement syntax width.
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
            SyntaxToken lastClauseToken = clauses[clauses.Count - 1].GetLastToken();
            SyntaxToken preceding = firstWhere.GetPreviousToken();

            if (!preceding.Span.ConnectsOnTheSameLineWith(firstWhere.Span, node.SyntaxTree, cancellationToken))
            {
                return (node, false);
            }

            // Clauses kept inline by ReformatConstraintSection span lines only through breaks their constraints will
            // join, so their width measures as joined.
            bool clausesSpanLines =
                !firstWhere.Span.ConnectsOnTheSameLineWith(lastClauseToken.Span, node.SyntaxTree, cancellationToken);

            bool exceeded =
                clausesSpanLines
                    ? node.IsJoinedMaxLineLengthExceeded(options, firstWhere, lastClauseToken, cancellationToken)
                        || node.IsJoinedSyntaxLineWidthExceeded(
                            firstWhere,
                            lastClauseToken,
                            TypeDeclarationWidthExtensions.PlacementSyntaxWidthLimit,
                            options.IndentSize,
                            cancellationToken
                        )
                    : node.IsMaxLineLengthExceeded(options, firstWhere, cancellationToken)
                        || node.IsSyntaxLineWidthExceeded(
                            firstWhere,
                            TypeDeclarationWidthExtensions.PlacementSyntaxWidthLimit,
                            options.IndentSize,
                            cancellationToken
                        );

            if (!exceeded)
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

    extension(TextSpan span)
    {
        /// <summary>
        /// Classifies a host span as it will be after contained children's own joins: an empty parameter list's
        /// whitespace-only interior join, a base list whose entries' joins leave it single-line, and constraint joins
        /// that leave a constraint single-line. Lets a host classify header shape before those joins without applying
        /// or requesting them. Other breaks count.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Span from class through the body:
        /// // false: the constraint joins its question token, leaving "class C<T> where T : class? { }"
        /// class C<T> where T : class
        ///     ? { }
        /// // true: the comment keeps the question token separated
        /// class C<T> where T : class // keep
        ///     ? { }
        /// ]]></code></example>
        internal bool IsMultilineAfterJoins(
            ParameterListSyntax? list,
            SyntaxList<TypeParameterConstraintClauseSyntax> clauses,
            SyntaxTree syntaxTree,
            CancellationToken cancellationToken,
            BaseListSyntax? singleLineBaseList = null
        )
        {
            List<TextSpan> joined = [];

            if (list is not null && span.Contains(list.Span) && list.IsSingleLineAfterEmptyJoin(cancellationToken))
            {
                joined.Add(list.Span);
            }

            if (singleLineBaseList is not null && span.Contains(singleLineBaseList.Span))
            {
                joined.Add(singleLineBaseList.Span);
            }

            foreach (TypeParameterConstraintClauseSyntax clause in clauses)
            {
                foreach (TypeParameterConstraintSyntax constraint in clause.Constraints)
                {
                    if (span.Contains(constraint.Span) && !constraint.WillBeMultiline(cancellationToken))
                    {
                        joined.Add(constraint.Span);
                    }
                }
            }

            int start = span.Start;

            foreach (TextSpan child in joined.OrderBy(child => child.Start))
            {
                if (TextSpan.FromBounds(start, child.Start).IsMultiline(syntaxTree, cancellationToken))
                {
                    return true;
                }

                start = child.End;
            }

            return TextSpan.FromBounds(start, span.End).IsMultiline(syntaxTree, cancellationToken);
        }
    }
}
