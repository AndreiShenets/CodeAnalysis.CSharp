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
        /// Normalizes direct prefix, constraint, and comma boundaries at one level beyond where.
        /// Preserves parent-owned clause placement, exterior trivia, and individual constraint interiors.
        /// </summary>
        /// <example>
        /// With default options and parent-established baseline 1:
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
        ///         new()
        /// { }
        /// ]]></code>
        /// </example>
        internal (TypeParameterConstraintClauseSyntax Node, bool Changed) Reformat(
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
            NormalizeBoundary(node.WhereKeyword, node.Name, false);
            NormalizeBoundary(node.Name.GetLastToken(), node.ColonToken, expanded);
            SyntaxToken previous = node.ColonToken;
            bool first = true;

            // Evaluate the original snapshot and merge both edges of single-token direct parts.
            foreach (SyntaxNodeOrToken part in node.Constraints.GetWithSeparators())
            {
                cancellationToken.ThrowIfCancellationRequested();
                NormalizeBoundary(previous, part, expanded && part.IsNode && !first);
                previous = part.IsNode ? part.AsNode()!.GetLastToken() : part.AsToken();
                first = false;
            }

            if (replacements.Count > 0)
            {
                node = node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]);
            }

            // Moving the colon can make a previously trailing boundary eligible in this same fix.
            (node, bool rejoined) = node.JoinFirstConstraint(cancellationToken);
            return (node, joined || replacements.Count > 0 || rejoined);

            // Only the two boundary edges move: delegated child lines never shift with their starts.
            // At baseline 1, the class/new boundary above becomes a break before new at level 2.
            void NormalizeBoundary(SyntaxToken preceding, SyntaxNodeOrToken following, bool required)
            {
                (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                    preceding.ReformatBoundaryTrivia(
                        following,
                        BoundaryLayout.Structural(indentCount + 1, required),
                        options,
                        newLine,
                        cancellationToken
                    );

                if (trailingChanged)
                {
                    SyntaxToken current = replacements.TryGetValue(preceding, out SyntaxToken replacement) ? replacement : preceding;
                    replacements[preceding] = current.WithTrailingTrivia(trailing);
                }

                if (leadingChanged)
                {
                    SyntaxToken token = following.IsNode ? following.AsNode()!.GetFirstToken() : following.AsToken();
                    SyntaxToken current = replacements.TryGetValue(token, out SyntaxToken replacement) ? replacement : token;
                    replacements[token] = current.WithLeadingTrivia(leading);
                }
            }
        }

        /// <summary>
        /// Joins only a leading colon to the first constraint; preserves barriers and already-inline spacing.
        /// Does not join a trailing colon or alter name/constraint interiors.
        /// </summary>
        /// <example>
        /// At parent-established baseline 1, applying only this join:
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
        ///         class
        /// { }
        /// // After (unchanged, Changed = false):
        /// class C<T>
        ///     where T
        ///         : // guard
        ///         class
        /// { }
        /// ]]></code>
        /// </example>
        internal (TypeParameterConstraintClauseSyntax Node, bool Changed) JoinFirstConstraint(CancellationToken cancellationToken)
        {
            if (node.Constraints.Count == 0
                || node.Name.GetLastToken().Span.ConnectsOnTheSameLineWith(node.ColonToken.Span, node.SyntaxTree, cancellationToken)
            )
            {
                return (node, false);
            }

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                node.ColonToken.JoinWhitespaceOnlyBoundary(
                    node.Constraints[0], SyntaxFactory.TriviaList(SyntaxFactory.Space), cancellationToken
                );

            return changed
                ? (node.WithColonToken(node.ColonToken.WithTrailingTrivia(trailing))
                    .WithConstraints(node.Constraints.Replace(node.Constraints[0], node.Constraints[0].WithLeadingTrivia(leading))), true)
                : (node, false);
        }
    }
}
