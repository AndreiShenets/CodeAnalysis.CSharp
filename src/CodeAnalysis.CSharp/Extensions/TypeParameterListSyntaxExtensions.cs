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
            if (node.ContainsDiagnostics)
            {
                return (node, false);
            }

            bool expanded =
                expandForWidth
                || !node.LessThanToken.Span.ConnectsOnTheSameLineWith(node.GreaterThanToken.Span, node.SyntaxTree, cancellationToken);

            Dictionary<SyntaxToken, SyntaxToken> replacements = [];
            SyntaxToken previous = node.LessThanToken;

            // Enumerate only direct parts. All trivia decisions use the original snapshot;
            // merging token edits preserves both edges of a single-token entry.
            foreach (SyntaxNodeOrToken part in node.ChildNodesAndTokens())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (part == node.LessThanToken)
                {
                    continue;
                }

                bool closer = part == node.GreaterThanToken;
                (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                    previous.ReformatBoundaryTrivia(
                        part,
                        BoundaryLayout.Attached(indentCount + (closer ? 0u : 1u), expanded && (part.IsNode || closer)),
                        options,
                        newLine,
                        cancellationToken
                    );

                if (trailingChanged)
                {
                    SyntaxToken current = replacements.TryGetValue(previous, out SyntaxToken replacement) ? replacement : previous;
                    replacements[previous] = current.WithTrailingTrivia(trailing);
                }

                SyntaxToken first = part.IsNode ? part.AsNode()!.GetFirstToken() : part.AsToken();
                if (leadingChanged)
                {
                    SyntaxToken current = replacements.TryGetValue(first, out SyntaxToken replacement) ? replacement : first;
                    replacements[first] = current.WithLeadingTrivia(leading);
                }

                previous = part.IsNode ? part.AsNode()!.GetLastToken() : part.AsToken();
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
        }
    }
}
