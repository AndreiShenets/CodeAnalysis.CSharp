using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class TypeParameterListSyntaxExtensions
{
    extension(TypeParameterListSyntax node)
    {
        /// <summary>
        /// Normalizes entry, comma, and closer boundaries at the supplied opener baseline.
        /// Expands physical multiline lists or a caller-requested final width fallback.
        /// Preserves opener placement, exterior trivia, standalone commas, and entry interiors.
        /// </summary>
        /// <example>
        /// With default options and indentCount = 0 (parent placement already established):
        /// <code><![CDATA[
        /// // Before:
        /// class C<T,
        /// U>
        /// { }
        /// // After:
        /// class C<
        ///     T,
        ///     U
        /// >
        /// { }
        /// ]]></code>
        /// </example>
        internal (TypeParameterListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint indentCount,
            bool expandForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool expanded =
                expandForWidth
                || !node.LessThanToken.Span.ConnectsOnTheSameLineWith(node.GreaterThanToken.Span, node.SyntaxTree, cancellationToken);

            Dictionary<SyntaxToken, SyntaxToken> replacements = [];
            SyntaxToken previous = node.LessThanToken;

            // All trivia decisions use the original snapshot;
            // merging token edits preserves both edges of a single-token entry.
            foreach (SyntaxNodeOrToken part in node.Parameters.GetWithSeparators())
            {
                cancellationToken.ThrowIfCancellationRequested();
                NormalizeBoundary(previous, part, indentCount + 1, expanded && part.IsNode);
                previous = part.IsNode ? part.AsNode()!.GetLastToken() : part.AsToken();
            }

            NormalizeBoundary(previous, node.GreaterThanToken, indentCount, expanded);

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);

            // Collect only the two trivia edges at this boundary, preserving entry interiors.
            // A required comma / entry break at level 1 with default options:
            // Before:
            // class C<T, U> { }
            // After this boundary alone (other boundaries are separate calls):
            // class C<T,
            //     U> { }
            void NormalizeBoundary(SyntaxToken preceding, SyntaxNodeOrToken following, uint indentation, bool required)
            {
                (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                    preceding.ReformatBoundaryTrivia(
                        following,
                        BoundaryLayout.Attached(indentation, required),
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
                    SyntaxToken first = following.IsNode ? following.AsNode()!.GetFirstToken() : following.AsToken();
                    SyntaxToken current = replacements.TryGetValue(first, out SyntaxToken replacement) ? replacement : first;
                    replacements[first] = current.WithLeadingTrivia(leading);
                }
            }
        }
    }
}
