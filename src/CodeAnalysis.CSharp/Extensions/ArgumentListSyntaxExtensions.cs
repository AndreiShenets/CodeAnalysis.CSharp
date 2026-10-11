using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ArgumentListSyntaxExtensions
{
    extension(ArgumentListSyntax node)
    {
        /// <summary>Normalizes argument, comma and closer boundaries using the initializer-established opener baseline.</summary>
        /// <remarks>The caller gates initializer hosts. Preserves opener placement, argument interiors and standalone commas.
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
                    node.CloseParenToken.Span, node.SyntaxTree, cancellationToken)
                || (expandForWidth && node.Arguments.Count > 0);

            Dictionary<SyntaxToken, SyntaxToken> replacements = [];
            SyntaxToken previous = node.OpenParenToken;

            foreach (SyntaxNodeOrToken child in node.Arguments.GetWithSeparators())
            {
                cancellationToken.ThrowIfCancellationRequested();
                NormalizeBoundary(previous, child, indentCount + 1, expanded && child.IsNode);
                previous = child.IsNode ? child.AsNode()!.GetLastToken() : child.AsToken();
            }

            NormalizeBoundary(previous, node.CloseParenToken, indentCount, expanded);
            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);

            // Collect against one snapshot: an argument or comma can receive independent edits on both sides.
            // For an expanded list at level 2, a comma/argument edge becomes EOL plus twelve spaces.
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
