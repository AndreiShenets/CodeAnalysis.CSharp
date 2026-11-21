using System.Threading;
using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ListOpenerJoinExtensions
{
    extension<TNode>(TNode node) where TNode : SyntaxNode
    {
        /// <summary>
        /// Joins a declaration's direct type-parameter or parameter list opener to the preceding header token with no
        /// separator when only whitespace separates them. Non-whitespace trivia protects separation; list interiors and
        /// other header boundaries are unchanged. An absent list leaves the node unchanged.
        /// </summary>
        /// <example>Joining the type-parameter list after the name, then the parameter list after its closer:
        /// <code><![CDATA[
        /// // Before:
        /// void M
        ///     <T>
        ///
        ///     (T value) { }
        /// // After:
        /// void M<T>(T value) { }
        /// // Before and After (unchanged: the comment protects the opener):
        /// void M // type parameters
        ///     <T>(T value) { }
        /// ]]></code></example>
        internal (TNode Node, bool Changed) JoinListOpener(
            SyntaxToken previous,
            SyntaxNode? list,
            CancellationToken cancellationToken
        )
        {
            if (list is null)
            {
                return (node, false);
            }

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                previous.JoinWhitespaceOnlyBoundary(list, default, cancellationToken);

            if (!joined)
            {
                return (node, false);
            }

            SyntaxToken opener = list.GetFirstToken();

            TNode result =
                node.ReplaceTokens(
                    [previous, opener],
                    (original, _) =>
                        original == previous
                            ? original.WithTrailingTrivia(trailing)
                            : original.WithLeadingTrivia(leading)
                );

            return (result, true);
        }
    }
}
