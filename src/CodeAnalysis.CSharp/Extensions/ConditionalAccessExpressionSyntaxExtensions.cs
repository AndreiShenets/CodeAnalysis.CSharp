using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ConditionalAccessExpressionSyntaxExtensions
{
    extension(ConditionalAccessExpressionSyntax node)
    {
        /// <summary>
        /// Formats the receiver / <c>?</c> and <c>?</c> / bound-part boundaries. Before a member binding, <c>?.</c>
        /// is a hop: a whitespace-only <c>?</c> / <c>.</c> break moves <c>?</c> down to lead it, a protected
        /// binding stays at the <c>?</c> line's level, and the hop starts its own line one level beyond the chain
        /// start when the chain's shared decision breaks it. Before an element binding, <c>?[</c> is an attached
        /// block: whitespace-only breaks around <c>?</c> join with no separator, and a protected <c>?</c> continues
        /// the receiver's last line one level in. The receiver and bound-part interiors stay with their owners.
        /// </summary>
        /// <example>At chain level 3 with default options:
        /// <code>
        /// // Before:
        ///             items?.Next?.Next?.DisplayName
        /// // After (this access owns only the first ?. hop, which stays on the head line):
        ///             items?.Next
        ///                 ?.Next
        ///                 ?.DisplayName
        /// // Before:
        ///             items.FilterBy(value)?
        ///                 .OrderBy(value)
        /// // After:
        ///             items.FilterBy(value)
        ///                 ?.OrderBy(value)
        /// // Before:
        ///             items
        ///                 ?[first]
        /// // After:
        ///             items?[first]
        /// </code></example>
        internal (ConditionalAccessExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken question = node.OperatorToken;
            SyntaxToken receiverEnd = node.Expression.GetLastToken();
            SyntaxToken boundStart = node.WhenNotNull.GetFirstToken();

            if (node.GetConditionalBinding() is not MemberBindingExpressionSyntax)
            {
                return node.JoinElementBinding(receiverEnd, question, boundStart, options, indentationWalker, newLine, cancellationToken);
            }

            ExpressionSyntax contextual = indentationWalker.GetInContext(node);
            AccessChain chain = contextual.GetAccessChain();
            AccessChain.Hop? hop = chain.FindCountedHop(contextual);

            uint hopIndentCount = indentationWalker.GetIndentCount(contextual.GetAccessChainRoot()) + 1;

            bool hopBreaks =
                hop is not null
                && chain.WillBreakBefore(hop, options, indentationWalker, cancellationToken);

            // A receiver invocation that chops only for the head line it shares with the hop expands the chain, so
            // the hop moves first and its bound part is laid out on the hop line; the receiver still measures the
            // shared line through the walker.
            bool receiverChopsForWidth =
                !hopBreaks
                && hop is not null
                && chain.WillReceiverChopForWidth(hop, options, indentationWalker, cancellationToken);

            indentationWalker.HideFirstPartBreakForWidth(node, receiverChopsForWidth ? default(SyntaxTriviaList) : null);

            hopBreaks |= receiverChopsForWidth;

            ConditionalAccessExpressionSyntax result = node;
            bool questionMoved = false;

            (SyntaxTriviaList questionTrailing, SyntaxTriviaList boundLeading, bool joined) =
                question.JoinWhitespaceOnlyBoundary(node.WhenNotNull, default, cancellationToken);

            if (joined)
            {
                SyntaxTriviaList moved = question.TrailingTrivia.AddRange(boundStart.LeadingTrivia);

                result =
                    node.ReplaceTokens(
                        [receiverEnd, question, boundStart],
                        (original, _) =>
                            original == receiverEnd
                                ? original.WithTrailingTrivia(original.TrailingTrivia.AddRange(moved))
                                : original == question
                                    ? original.WithTrailingTrivia(questionTrailing)
                                    : original.WithLeadingTrivia(boundLeading)
                    );

                questionMoved = true;
            }

            (result, bool hopChanged) =
                result.ReformatBoundaries(
                    [result.Expression, result.OperatorToken],
                    BoundaryLayout.Structural(hopIndentCount, hopBreaks),
                    options,
                    newLine,
                    cancellationToken
                );

            uint boundIndentCount =
                hopBreaks
                    ? hopIndentCount
                    : indentationWalker.GetIndentCount(((ConditionalAccessExpressionSyntax)contextual).WhenNotNull);

            (result, bool boundChanged) =
                result.ReformatBoundaries(
                    [result.OperatorToken, result.WhenNotNull],
                    BoundaryLayout.Structural(boundIndentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, questionMoved || hopChanged || boundChanged);
        }

        /// <summary>
        /// Predicts whether this conditional access will be multiline after formatting: it already spans lines, its
        /// own <c>?.</c> hop breaks under the chain's decision, or its receiver or bound part will be multiline.
        /// Read-only.
        /// </summary>
        /// <example>For <c>items?.Next?.Next?.DisplayName</c>: true. For <c>items?[first]</c> and <c>items</c> /
        /// <c>?[first]</c>: false, since breaks around <c>?</c> before an element binding join.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            if (node.GetConditionalBinding() is not MemberBindingExpressionSyntax)
            {
                return ((SyntaxNodeOrToken)node.Expression).StaysSeparatedFrom(node.OperatorToken, cancellationToken)
                    || ((SyntaxNodeOrToken)node.OperatorToken).StaysSeparatedFrom(node.WhenNotNull, cancellationToken)
                    || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken)
                    || node.WhenNotNull.WillBeMultiline(options, indentationWalker, cancellationToken);
            }

            if (node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken))
            {
                return true;
            }

            ExpressionSyntax contextual = indentationWalker.GetInContext(node);
            AccessChain chain = contextual.GetAccessChain();

            return (
                    chain.FindCountedHop(contextual) is { } hop
                    && chain.WillBreakBefore(hop, options, indentationWalker, cancellationToken)
                )
                || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken)
                || node.WhenNotNull.WillBeMultiline(options, indentationWalker, cancellationToken);
        }

        /// <summary>
        /// Joins whitespace-only breaks around the <c>?</c> of an element binding with no separator; a protected
        /// <c>?</c> keeps its line, one level beyond the receiver's last line, and a binding kept below a protected
        /// <c>?</c> stays at that line's level, with gaps removed.
        /// </summary>
        /// <example>At level 3:
        /// <code>
        /// // Before:
        ///             items? // keep
        ///
        ///             [0]
        /// // After:
        ///             items? // keep
        ///             [0]
        /// </code></example>
        private (ConditionalAccessExpressionSyntax Node, bool Changed) JoinElementBinding(
            SyntaxToken receiverEnd,
            SyntaxToken question,
            SyntaxToken boundStart,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (SyntaxTriviaList receiverTrailing, SyntaxTriviaList questionLeading, bool receiverJoined) =
                receiverEnd.JoinWhitespaceOnlyBoundary(question, default, cancellationToken);

            (SyntaxTriviaList questionTrailing, SyntaxTriviaList boundLeading, bool boundJoined) =
                question.JoinWhitespaceOnlyBoundary(node.WhenNotNull, default, cancellationToken);

            if (receiverJoined || boundJoined)
            {
                return (
                    node.ReplaceTokens(
                        [receiverEnd, question, boundStart],
                        (original, _) =>
                            original == receiverEnd
                                ? receiverJoined ? original.WithTrailingTrivia(receiverTrailing) : original
                                : original == question
                                    ? original
                                        .WithLeadingTrivia(receiverJoined ? questionLeading : original.LeadingTrivia)
                                        .WithTrailingTrivia(boundJoined ? questionTrailing : original.TrailingTrivia)
                                    : boundJoined ? original.WithLeadingTrivia(boundLeading) : original
                    ),
                    true
                );
            }

            ConditionalAccessExpressionSyntax contextual = indentationWalker.GetInContext(node);

            (ConditionalAccessExpressionSyntax result, bool questionChanged) =
                node.ReformatBoundaries(
                    [node.Expression, node.OperatorToken],
                    BoundaryLayout.Structural(indentationWalker.GetIndentCount(contextual.OperatorToken), breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool boundChanged) =
                result.ReformatBoundaries(
                    [result.OperatorToken, result.WhenNotNull],
                    BoundaryLayout.Structural(indentationWalker.GetIndentCount(contextual.WhenNotNull), breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, questionChanged || boundChanged);
        }
    }

    extension(ConditionalAccessExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this conditional access expression's own parts to the separators of Roslyn's
        /// default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// c ? [0]
        /// // After:
        /// c?[0]
        /// ]]></code></example>
        internal (ConditionalAccessExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this conditional access expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Expression) => InlineSeparator.None,
                _ when left.Is(node.OperatorToken) => InlineSeparator.None,
                _ => null
            };
    }
}
