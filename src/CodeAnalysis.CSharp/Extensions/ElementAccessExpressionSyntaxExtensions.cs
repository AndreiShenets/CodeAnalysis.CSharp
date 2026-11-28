using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ElementAccessExpressionSyntaxExtensions
{
    extension(ElementAccessExpressionSyntax node)
    {
        /// <summary>
        /// Formats the element access's only owned boundary, between the receiver and <c>[</c>. The bracket list
        /// is an attached block, never a hop: a whitespace-only break joins with no separator, including after a
        /// multiline receiver; inline spacing is preserved. A protected opener keeps its own line, one level beyond
        /// the line where the receiver ends, with gaps removed. The receiver and list interiors stay with their
        /// owners; there is no element-access width step.
        /// </summary>
        /// <example>At statement level 3:
        /// <code>
        /// // Before:
        ///             items
        ///                 [value]
        ///             items // keep
        ///             [value]
        /// // After:
        ///             items[value]
        ///             items // keep
        ///                 [value]
        /// </code></example>
        internal (ElementAccessExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken receiverEnd = node.Expression.GetLastToken();
            SyntaxToken opener = node.ArgumentList.OpenBracketToken;

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                receiverEnd.JoinWhitespaceOnlyBoundary(opener, default, cancellationToken);

            if (joined)
            {
                return (
                    node.ReplaceTokens(
                        [receiverEnd, opener],
                        (original, _) =>
                            original == receiverEnd
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    ),
                    true
                );
            }

            if (receiverEnd.Span.ConnectsOnTheSameLineWith(opener.Span, node.SyntaxTree, cancellationToken))
            {
                return (node, false);
            }

            // A protected opener continues one level beyond the line where the receiver ends, resolved in the
            // access's current context so a reconciled snapshot sees the receiver's line as it now stands.
            SyntaxToken receiverLineStart = indentationWalker.GetInContext(node).Expression.GetLastToken();

            while (receiverLineStart.GetPreviousToken() is { RawKind: not 0 } previous
                && previous.Span.ConnectsOnTheSameLineWith(receiverLineStart.Span, previous.SyntaxTree!, cancellationToken)
            )
            {
                receiverLineStart = previous;
            }

            return node.ReformatBoundaries(
                [node.Expression, node.ArgumentList],
                BoundaryLayout.Structural(indentationWalker.GetIndentCount(receiverLineStart) + 1, breakRequired: false),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>
        /// Predicts whether this element access will be multiline after formatting: protective trivia keeps <c>[</c>
        /// below the receiver, or the receiver or bracket list will be multiline. A whitespace-only receiver /
        /// <c>[</c> break joins. It has no width step of its own. Read-only.
        /// </summary>
        /// <example><c>items.FilterBy(value).OrderBy(value).ThenBy(value)[0]</c>: true. <c>items[0]</c> and
        /// <c>items</c> / <c>[0]</c>: false.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            ((SyntaxNodeOrToken)node.Expression).StaysSeparatedFrom(node.ArgumentList, cancellationToken)
            || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken)
            || node.ArgumentList.WillBeMultiline(options, indentationWalker, cancellationToken);
    }

    extension(ElementAccessExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this element access expression's own parts to the separators of Roslyn's
        /// default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// call [1]
        /// // After:
        /// call[1]
        /// ]]></code></example>
        internal (ElementAccessExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this element access expression's direct parts;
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
