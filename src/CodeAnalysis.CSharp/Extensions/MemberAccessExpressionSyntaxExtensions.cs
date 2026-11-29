using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class MemberAccessExpressionSyntaxExtensions
{
    extension(MemberAccessExpressionSyntax node)
    {
        /// <summary>
        /// Formats this access's own hop in its chain (<c>.</c>, <c>-&gt;</c>, or <c>!.</c> after a null-forgiving
        /// receiver) for both member-access kinds. A whitespace-only dot / name break joins; a protected name stays
        /// at its dot line's level. A whitespace-only <c>!</c> / <c>.</c> break moves <c>!</c> down to lead the hop.
        /// The hop starts its own line, one level beyond the chain start, when the chain's shared decision breaks
        /// it; an authored separated hop keeps its line at that level with gaps removed. Static-path hops keep
        /// their placement. The receiver interior, name interior and attached blocks stay with their owners.
        /// </summary>
        /// <example>At chain level 3 with default options:
        /// <code>
        /// // Before:
        ///             items.FilterBy(value).OrderBy(value).ThenBy(value)
        /// // After (this access owns only the break before .ThenBy; the others own theirs):
        ///             items.FilterBy(value)
        ///                 .OrderBy(value)
        ///                 .ThenBy(value)
        /// // Before:
        ///             items!
        ///                 .Next!
        ///                 .FilterBy(value)
        /// // After:
        ///             items
        ///                 !.Next
        ///                 !.FilterBy(value)
        /// // Before and after (unchanged: two short simple hops):
        ///             items.FilterBy(value).OrderBy(value)
        /// </code></example>
        internal (MemberAccessExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            ExpressionSyntax contextual = indentationWalker.GetInContext(node);
            AccessChain chain = contextual.GetAccessChain();
            AccessChain.Hop? hop = chain.FindCountedHop(contextual);

            uint hopIndentCount = indentationWalker.GetIndentCount(contextual.GetAccessChainRoot()) + 1;

            bool hopBreaks =
                hop is not null
                && chain.WillBreakBefore(hop, options, indentationWalker, cancellationToken);

            (MemberAccessExpressionSyntax result, bool bangMoved) = node.MoveSplitBang(cancellationToken);

            bool hopChanged = false;

            if (hop is not null)
            {
                SyntaxToken leading = result.GetHopLeadingToken();

                (result, hopChanged) =
                    result.ReformatBoundaries(
                        [leading.GetPreviousToken(), leading],
                        BoundaryLayout.Structural(hopIndentCount, hopBreaks),
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            uint nameIndentCount =
                hopBreaks
                    ? hopIndentCount
                    : indentationWalker.GetIndentCount(contextual is MemberAccessExpressionSyntax access ? access.Name : node.Name);

            (result, bool nameChanged) =
                result.ReformatHopName(
                    result.OperatorToken,
                    result.Name,
                    nameIndentCount,
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, bangMoved || hopChanged || nameChanged);
        }

        /// <summary>
        /// Predicts whether this access will be multiline after formatting: an authored hop break remains before
        /// the operator, protective trivia keeps the name below the operator, its own hop breaks under the chain's
        /// decision, or its receiver or name will be multiline. A whitespace-only operator / name break joins.
        /// Read-only.
        /// </summary>
        /// <example>For <c>items.FilterBy(value).OrderBy(value).ThenBy</c>: true. For <c>items.Count</c> and
        /// <c>s.</c> / <c>Length</c>: false.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken receiverEnd = node.Expression.GetLastToken();

            if (!receiverEnd.Span.ConnectsOnTheSameLineWith(node.OperatorToken.Span, node.SyntaxTree, cancellationToken)
                || ((SyntaxNodeOrToken)node.OperatorToken).StaysSeparatedFrom(node.Name, cancellationToken)
                || node.Name.WillBeMultiline(options, indentationWalker, cancellationToken)
            )
            {
                return true;
            }

            ExpressionSyntax contextual = indentationWalker.GetInContext(node);
            AccessChain chain = contextual.GetAccessChain();

            return (
                    chain.FindCountedHop(contextual) is { } hop
                    && chain.WillBreakBefore(hop, options, indentationWalker, cancellationToken)
                )
                || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken);
        }

        /// <summary>Returns the token leading this access's hop: <c>!</c> after a null-forgiving receiver, otherwise
        /// the operator.</summary>
        private SyntaxToken GetHopLeadingToken() =>
            node.Expression is PostfixUnaryExpressionSyntax
            {
                RawKind: (int)SyntaxKind.SuppressNullableWarningExpression
            } bang
                ? bang.OperatorToken
                : node.OperatorToken;

        /// <summary>
        /// Moves a null-forgiving <c>!</c> down to lead the hop when only whitespace separates it from the dot.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// items!
        ///     .Next
        /// // After (the hop placement then indents it):
        /// items
        /// !.Next
        /// </code></example>
        private (MemberAccessExpressionSyntax Node, bool Changed) MoveSplitBang(CancellationToken cancellationToken)
        {
            if (node.Expression is not PostfixUnaryExpressionSyntax
                {
                    RawKind: (int)SyntaxKind.SuppressNullableWarningExpression
                } bang
            )
            {
                return (node, false);
            }

            SyntaxToken operandEnd = bang.Operand.GetLastToken();
            SyntaxToken bangToken = bang.OperatorToken;
            SyntaxToken dot = node.OperatorToken;

            (SyntaxTriviaList bangTrailing, SyntaxTriviaList dotLeading, bool joined) =
                bangToken.JoinWhitespaceOnlyBoundary(dot, default, cancellationToken);

            if (!joined
                || !operandEnd.Span.ConnectsOnTheSameLineWith(bangToken.Span, node.SyntaxTree, cancellationToken)
            )
            {
                return (node, false);
            }

            SyntaxTriviaList moved = bangToken.TrailingTrivia.AddRange(dot.LeadingTrivia);

            return (
                node.ReplaceTokens(
                    [operandEnd, bangToken, dot],
                    (original, _) =>
                        original == operandEnd
                            ? original.WithTrailingTrivia(original.TrailingTrivia.AddRange(moved))
                            : original == bangToken
                                ? original.WithTrailingTrivia(bangTrailing)
                                : original.WithLeadingTrivia(dotLeading)
                ),
                true
            );
        }
    }

    extension<TNode>(TNode node) where TNode : SyntaxNode
    {
        /// <summary>
        /// Formats a hop's dot / name boundary: a whitespace-only break joins with no separator; a comment keeps the
        /// name on its own line at the supplied level, the level of the dot's line, with gaps removed.
        /// </summary>
        /// <example>With the dot line at level 4:
        /// <code>
        /// // Before:
        ///                 .
        ///                 OrderBy(value)
        ///                 . // keep
        ///                         Name
        /// // After:
        ///                 .OrderBy(value)
        ///                 . // keep
        ///                 Name
        /// </code></example>
        internal (TNode Node, bool Changed) ReformatHopName(
            SyntaxToken dot,
            SimpleNameSyntax name,
            uint nameIndentCount,
            FormattingOptions options,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken nameStart = name.GetFirstToken();

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                dot.JoinWhitespaceOnlyBoundary(name, default, cancellationToken);

            if (joined)
            {
                return (
                    node.ReplaceTokens(
                        [dot, nameStart],
                        (original, _) =>
                            original == dot
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    ),
                    true
                );
            }

            return node.ReformatBoundaries(
                [dot, nameStart],
                BoundaryLayout.Structural(nameIndentCount, breakRequired: false),
                options,
                newLine,
                cancellationToken
            );
        }
    }

    extension(MemberAccessExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this member access expression's own parts to the separators of Roslyn's default
        /// C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// e . Data
        /// // After:
        /// e.Data
        /// ]]></code></example>
        internal (MemberAccessExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this member access expression's direct parts;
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
