using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class CreationHeaderExtensions
{
    extension<TNode>(TNode node) where TNode : ExpressionSyntax
    {
        /// <summary>
        /// Joins a whitespace-only header break with the supplied separator, or places a comment-protected
        /// following part on its own line at the supplied level with gaps removed. Standalone comments before the
        /// following part use <paramref name="commentIndentCount"/> when supplied, otherwise the same level.
        /// Inline spacing stays.
        /// </summary>
        /// <example>With separator one space and level 3:
        /// <code>
        /// // Before:
        ///         new
        ///
        ///             P()
        /// // After:
        ///         new P()
        /// // Before:
        ///         new // keep
        ///         P()
        /// // After:
        ///         new // keep
        ///             P()
        /// </code></example>
        internal (TNode Node, bool Changed) ReformatHeaderBoundary(
            SyntaxToken previous,
            SyntaxNodeOrToken following,
            SyntaxTriviaList separator,
            uint indentCount,
            FormattingOptions options,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken,
            uint? commentIndentCount = null
        )
        {
            SyntaxToken first =
                following.IsNode
                    ? following.AsNode()!.GetFirstToken()
                    : following.AsToken();

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                previous.JoinWhitespaceOnlyBoundary(following, separator, cancellationToken);

            if (joined)
            {
                return (
                    node.ReplaceTokens(
                        [previous, first],
                        (original, _) =>
                            original == previous
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    ),
                    true
                );
            }

            if (previous.Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, cancellationToken))
            {
                return (node, false);
            }

            return node.ReformatBoundaries(
                [previous, following],
                BoundaryLayout.Structural(indentCount, breakRequired: false)
                    .WithCommentIndent(commentIndentCount ?? indentCount),
                options,
                newLine,
                cancellationToken
            );
        }
    }
}
