using System.Threading;
using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class NameSeparatorExtensions
{
    extension<TNode>(TNode node) where TNode : SyntaxNode
    {
        /// <summary>
        /// Joins whitespace-only breaks on either side of a name separator (<c>.</c> or <c>::</c>) with no
        /// separator. Guarded and already-inline boundaries are unchanged.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// // Before:
        /// global
        ///     ::System
        /// // After (Changed = true):
        /// global::System
        /// // Unchanged: global // alias
        /// //                 ::System
        /// ]]></code></example>
        internal (TNode Node, bool Changed) JoinSeparatorBoundaries(
            SyntaxToken before,
            SyntaxToken separator,
            SyntaxToken after,
            CancellationToken cancellationToken
        )
        {
            (SyntaxTriviaList beforeTrailing, SyntaxTriviaList separatorLeading, bool beforeJoined) =
                before.JoinWhitespaceOnlyBoundary(separator, default, cancellationToken);

            (SyntaxTriviaList separatorTrailing, SyntaxTriviaList afterLeading, bool afterJoined) =
                separator.JoinWhitespaceOnlyBoundary(after, default, cancellationToken);

            if (!beforeJoined && !afterJoined)
            {
                return (node, false);
            }

            return (
                node.ReplaceTokens(
                    [before, separator, after],
                    (original, _) =>
                        original == before
                            ? original.WithTrailingTrivia(beforeTrailing)
                            : original == separator
                                ? original
                                    .WithLeadingTrivia(separatorLeading)
                                    .WithTrailingTrivia(separatorTrailing)
                                : original.WithLeadingTrivia(afterLeading)
                ),
                true
            );
        }
    }

    extension(SyntaxToken token)
    {
        /// <summary>
        /// Returns whether a break between this token and the following one remains after joining: the tokens
        /// are on different lines and the boundary carries protective trivia. Read-only.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// System
        ///     .Int32          // false: whitespace-only
        /// System // root
        ///     .Int32          // true
        /// ]]></code></example>
        internal bool KeepsSeparatedFrom(SyntaxToken following, CancellationToken cancellationToken) =>
            !token.Span.ConnectsOnTheSameLineWith(following.Span, token.SyntaxTree!, cancellationToken)
            && !token.JoinWhitespaceOnlyBoundary(following, default, cancellationToken).Changed;
    }
}
