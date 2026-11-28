using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class InvocationExpressionSyntaxExtensions
{
    extension(InvocationExpressionSyntax node)
    {
        /// <summary>
        /// Formats the invocation's only owned boundary, between the callee and the argument-list opener.
        /// A whitespace-only break joins with no separator, including after a multiline callee; inline spacing is
        /// preserved. A comment-protected opener keeps its own line, one level beyond the line where the callee
        /// ends, with gaps removed. The callee interior and the argument list stay with their owners; there is no
        /// invocation width step.
        /// </summary>
        /// <example>At statement level 2:
        /// <code><![CDATA[
        /// // Before:
        ///         System.Math.Abs
        ///             (value);
        ///         value
        ///             .CompareTo // guard
        ///         (value);
        /// // After:
        ///         System.Math.Abs(value);
        ///         value
        ///             .CompareTo // guard
        ///                 (value);
        /// ]]></code></example>
        internal (InvocationExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken calleeEnd = node.Expression.GetLastToken();
            SyntaxToken opener = node.ArgumentList.OpenParenToken;

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                calleeEnd.JoinWhitespaceOnlyBoundary(opener, default, cancellationToken);

            if (joined)
            {
                return (
                    node.ReplaceTokens(
                        [calleeEnd, opener],
                        (original, _) =>
                            original == calleeEnd
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    ),
                    true
                );
            }

            if (calleeEnd.Span.ConnectsOnTheSameLineWith(opener.Span, node.SyntaxTree, cancellationToken))
            {
                return (node, false);
            }

            return node.ReformatBoundaries(
                [node.Expression, node.ArgumentList],
                BoundaryLayout.Structural(indentationWalker.GetIndentCount(node.ArgumentList), breakRequired: false),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>
        /// Predicts whether this invocation will be multiline after formatting: protective trivia keeps a break
        /// between its callee and argument list, or either will be multiline, such as an expanding chain callee. A
        /// whitespace-only callee / list break joins. The invocation has no width step of its own. Read-only.
        /// </summary>
        /// <example><c>M(x =&gt; { return x; })</c> and <c>items.FilterBy(value).OrderBy(value).ThenBy(value)</c>
        /// return true; <c>M(1)</c> at default width and <c>M</c> / <c>(1)</c> return false.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            ((SyntaxNodeOrToken)node.Expression).StaysSeparatedFrom(node.ArgumentList, cancellationToken)
            || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken)
            || node.ArgumentList.WillBeMultiline(options, indentationWalker, cancellationToken);
    }

    extension(InvocationExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this invocation expression's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// M ()
        /// // After:
        /// M()
        /// ]]></code></example>
        internal (InvocationExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this invocation expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Expression) => InlineSeparator.None,
                _ => null
            };
    }
}
