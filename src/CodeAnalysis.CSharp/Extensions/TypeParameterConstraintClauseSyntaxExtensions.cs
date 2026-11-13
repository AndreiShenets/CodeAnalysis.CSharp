using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class TypeParameterConstraintClauseSyntaxExtensions
{
    extension(TypeParameterConstraintClauseSyntax node)
    {
        /// <summary>
        /// Settles clause-owned boundaries before expanding a remaining single-line clause for full-line width.
        /// The host has established clause placement and completed its earlier width reductions.
        /// Constraint interiors and both exterior boundaries remain unchanged.
        /// </summary>
        /// <example>At baseline 1 and max_line_length = 25:
        /// <code><![CDATA[
        /// // Before:
        /// class C<T>
        ///     where T : class, new()
        /// { }
        /// // After:
        /// class C<T>
        ///     where T
        ///         : class,
        ///             new()
        /// { }
        /// // Before and after (unchanged at max_line_length = 26):
        /// class C<T>
        ///     where T : class, new()
        /// { }
        /// ]]></code></example>
        internal (TypeParameterConstraintClauseSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            (TypeParameterConstraintClauseSyntax normalized, bool changed) =
                node.ReformatStructure(options, indentCount, newLine, cancellationToken);

            if (normalized.Span.IsMultiline(normalized.SyntaxTree, cancellationToken)
                || !normalized.WhereKeyword.IsMaxLineLengthExceeded(options, cancellationToken)
            )
            {
                return (normalized, changed);
            }

            (TypeParameterConstraintClauseSyntax result, bool expanded) =
                normalized.ReformatCore(options, indentCount, true, newLine, cancellationToken);

            return (result, changed || expanded);
        }

        /// <summary>
        /// Normalizes direct prefix boundaries one level beyond where, and constraint/comma boundaries one level beyond
        /// the colon.
        /// Preserves parent-owned clause placement, exterior trivia, and opaque constraint interiors.
        /// </summary>
        /// <example>With default options and parent-established baseline 1:
        /// <code><![CDATA[
        /// // Before:
        /// class C<T>
        ///     where T : class,
        /// new()
        /// { }
        /// // After:
        /// class C<T>
        ///     where T
        ///         : class,
        ///             new()
        /// { }
        /// // Before (the clause is canonical and a comment protects the first constraint's separation):
        /// class C<T>
        ///     where T
        ///         : // guard
        ///             class
        /// { }
        /// // After (unchanged, Changed = false):
        /// class C<T>
        ///     where T
        ///         : // guard
        ///             class
        /// { }
        /// ]]></code></example>
        internal (TypeParameterConstraintClauseSyntax Node, bool Changed) ReformatStructure(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatCore(options, indentCount, false, newLine, cancellationToken);

        /// <summary>
        /// Applies structural normalization or the clause's selected width expansion, joining only eligible boundaries.
        /// Detached commas join their preceding constraints across whitespace; protective trivia retains separation.
        /// </summary>
        /// <example>At baseline 1 with default options:
        /// <code><![CDATA[
        /// // Before:
        /// class C<T>
        ///     where T
        ///         : class
        ///         , new()
        /// { }
        /// // After:
        /// class C<T>
        ///     where T
        ///         : class,
        ///             new()
        /// { }
        /// // Before and after (unchanged: the comment protects comma separation):
        /// class C<T>
        ///     where T
        ///         : class // guard
        ///             ,
        ///             new()
        /// { }
        /// ]]></code></example>
        private (TypeParameterConstraintClauseSyntax Node, bool Changed) ReformatCore(
            FormattingOptions options,
            uint indentCount,
            bool expandForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (node, bool joined) = node.JoinFirstConstraint(cancellationToken);
            bool expanded = expandForWidth || node.Span.IsMultiline(node.SyntaxTree, cancellationToken);
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];
            uint prefixIndentCount = indentCount + 1;
            uint constraintIndentCount = prefixIndentCount + 1;
            NormalizeBoundary(node.WhereKeyword, node.Name, prefixIndentCount, false);
            NormalizeBoundary(node.Name.GetLastToken(), node.ColonToken, prefixIndentCount, expanded);
            SyntaxToken previous = node.ColonToken;
            bool first = true;

            // Merge both edges against one snapshot: a keyword constraint can be a single token.
            foreach (SyntaxNodeOrToken part in node.Constraints.GetWithSeparators())
            {
                cancellationToken.ThrowIfCancellationRequested();

                NormalizeBoundary(
                    previous,
                    part,
                    constraintIndentCount,
                    expanded && part.IsNode && !first,
                    joinComma: part.IsToken
                );

                previous = part.IsNode ? part.AsNode()!.GetLastToken() : part.AsToken();
                first = false;
            }

            if (replacements.Count > 0)
            {
                node = node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]);
            }

            // Canonical colon movement can make a previously trailing boundary eligible in this fix.
            (node, bool rejoined) = node.JoinFirstConstraint(cancellationToken);
            return (node, joined || replacements.Count > 0 || rejoined);

            // Only boundary edges move; a constraint's descendant lines never shift with its start.
            void NormalizeBoundary(
                SyntaxToken preceding,
                SyntaxNodeOrToken following,
                uint boundaryIndentCount,
                bool required,
                bool joinComma = false
            )
            {
                (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                    preceding.ReformatBoundaryTrivia(
                        following,
                        BoundaryLayout.Structural(boundaryIndentCount, required),
                        options,
                        newLine,
                        cancellationToken
                    );

                if (joinComma)
                {
                    (SyntaxTriviaList joinedTrailing, SyntaxTriviaList joinedLeading, bool boundaryJoined) =
                        preceding.JoinWhitespaceOnlyBoundary(following, default, cancellationToken);

                    if (boundaryJoined)
                    {
                        trailing = joinedTrailing;
                        leading = joinedLeading;
                        trailingChanged = true;
                        leadingChanged = true;
                    }
                }

                if (trailingChanged)
                {
                    SyntaxToken current =
                        replacements.TryGetValue(preceding, out SyntaxToken replacement) ? replacement : preceding;

                    replacements[preceding] = current.WithTrailingTrivia(trailing);
                }

                if (leadingChanged)
                {
                    SyntaxToken token = following.IsNode ? following.AsNode()!.GetFirstToken() : following.AsToken();

                    SyntaxToken current =
                        replacements.TryGetValue(token, out SyntaxToken replacement) ? replacement : token;

                    replacements[token] = current.WithLeadingTrivia(leading);
                }
            }
        }

        /// <summary>
        /// Joins only a leading colon to the first constraint, preserving barriers and inline spacing.
        /// Name/constraint interiors and trailing-colon boundaries remain unchanged.
        /// </summary>
        /// <example>With parent-established baseline 1, applying only this join:
        /// <code><![CDATA[
        /// // Before:
        /// class C<T>
        ///     where T
        ///         :
        ///         class
        /// { }
        /// // After:
        /// class C<T>
        ///     where T
        ///         : class
        /// { }
        /// // Before:
        /// class C<T>
        ///     where T
        ///         : // guard
        ///             class
        /// { }
        /// // After (unchanged, Changed = false):
        /// class C<T>
        ///     where T
        ///         : // guard
        ///             class
        /// { }
        /// ]]></code></example>
        internal (TypeParameterConstraintClauseSyntax Node, bool Changed) JoinFirstConstraint(CancellationToken cancellationToken)
        {
            if (node.Constraints.Count == 0
                || node.Name.GetLastToken()
                    .Span
                    .ConnectsOnTheSameLineWith(
                        node.ColonToken.Span,
                        node.SyntaxTree,
                        cancellationToken
                    )
            )
            {
                return (node, false);
            }

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                node.ColonToken.JoinWhitespaceOnlyBoundary(
                    node.Constraints[0], SyntaxFactory.TriviaList(SyntaxFactory.Space), cancellationToken
                );

            return changed
                ? (
                    Node:
                        node.WithColonToken(node.ColonToken.WithTrailingTrivia(trailing))
                            .WithConstraints(
                                node.Constraints.Replace(
                                    node.Constraints[0],
                                    node.Constraints[0].WithLeadingTrivia(leading)
                                )
                            ),
                    Changed: true
                )
                : (Node: node, Changed: false);
        }
    }
}
