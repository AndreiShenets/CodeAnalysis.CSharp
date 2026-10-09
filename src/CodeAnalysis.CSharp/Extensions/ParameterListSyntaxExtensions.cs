using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ParameterListSyntaxExtensions
{
    extension(ParameterListSyntax node)
    {
        /// <summary>
        /// Normalizes parameter, comma, and closing-parenthesis boundaries using the opener's supplied baseline.
        /// Expands a nonempty list when its parentheses span lines or the caller requests width expansion.
        /// </summary>
        /// <remarks>
        /// Preserves opener placement, parameter interiors, inline spacing, and authored standalone commas.
        /// Empty lists retain their compact or multiline shape; syntax containing diagnostics is returned unchanged.
        /// </remarks>
        /// <example>
        /// Four-space indentation, <c>indentCount = 1</c>, and <c>expandForWidth = true</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M(int first, int second) { }
        /// }
        /// // After replacing the list (Changed = true; body placement belongs to the method):
        /// class C
        /// {
        ///     void M(
        ///         int first,
        ///         int second
        ///     ) { }
        /// }
        /// </code>
        /// </example>
        internal (ParameterListSyntax Node, bool Changed) Reformat(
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
                !node.OpenParenToken.Span.ConnectsOnTheSameLineWith(node.CloseParenToken.Span, node.SyntaxTree, cancellationToken)
                || (expandForWidth && node.Parameters.Count > 0);

            // Collect edits against one source snapshot: adjacent boundaries can share a token,
            // but neither boundary may inspect replacement spans as though they were source spans.
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];
            SyntaxToken previous = node.OpenParenToken;

            foreach (SyntaxNodeOrToken child in node.Parameters.GetWithSeparators())
            {
                cancellationToken.ThrowIfCancellationRequested();
                bool parameter = child.IsNode;
                NormalizeBoundary(previous, child, indentCount + 1, expanded && parameter);
                previous = child.IsNode ? child.AsNode()!.GetLastToken() : child.AsToken();
            }

            NormalizeBoundary(previous, node.CloseParenToken, indentCount, expanded);

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);

            // Collects trailing/leading trivia edits around a parameter, comma, or closing parenthesis.
            // indentation is the following part's level; required forces its break without changing its interior.
            // Merges into captured replacements so shared tokens retain edits from both adjacent boundaries.
            // With required = true, indentation = 2, and four-space indentation, for the comma / second parameter only:
            // Before:
            // class C
            // {
            //     void M(int first, int second) { }
            // }
            // After applying the collected replacements (other boundaries are handled by separate calls):
            // class C
            // {
            //     void M(int first,
            //         int second) { }
            // }
            void NormalizeBoundary(SyntaxToken preceding, SyntaxNodeOrToken following, uint indentation, bool required)
            {
                (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                    preceding.ReformatBoundaryTrivia(
                        following,
                        options,
                        indentation,
                        required,
                        newLine,
                        cancellationToken,
                        newLineAfterMultilineComment: false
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
