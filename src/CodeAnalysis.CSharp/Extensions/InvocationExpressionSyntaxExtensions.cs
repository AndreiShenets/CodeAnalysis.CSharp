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
        /// <remarks>When the argument list will be multiline, the callee is recorded so width checks inside it
        /// measure only up to <c>(</c>; see <see cref="PredictedArgumentBreakExtensions"/>.</remarks>
        internal (InvocationExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (InvocationExpressionSyntax result, bool changed) =
                node.ReformatOwnedLayout(options, indentationWalker, newLine, cancellationToken);

            if (!node.ContainsDiagnostics)
            {
                node.ArgumentList.RecordPredictedBreakAfter(
                    result.Expression,
                    options,
                    indentationWalker,
                    cancellationToken
                );
            }

            return (result, changed);
        }

        private (InvocationExpressionSyntax Node, bool Changed) ReformatOwnedLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.ContainsDiagnostics)
            {
                return (node, false);
            }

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
        /// Predicts whether this invocation will be multiline after formatting: it already spans lines, or its
        /// argument list will. The invocation has no width step of its own. Read-only.
        /// </summary>
        /// <example><c>M(x =&gt; { return x; })</c> returns true; <c>M(1)</c> at default width returns false.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.HasMultilineSpan(cancellationToken)
            || node.ArgumentList.WillBeMultiline(options, indentationWalker, cancellationToken);
    }
}
