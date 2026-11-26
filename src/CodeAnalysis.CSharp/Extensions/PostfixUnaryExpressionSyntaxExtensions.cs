using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class PostfixUnaryExpressionSyntaxExtensions
{
    extension(PostfixUnaryExpressionSyntax node)
    {
        /// <summary>
        /// Joins a whitespace-only break between the operand and its operator with no separator; protective trivia
        /// keeps the operator on its own line at the expression's baseline + 1 with structural gaps removed. A <c>!</c>
        /// that starts an access-chain hop (<c>!.</c>) belongs to the chain's layout and stays. No width-driven break
        /// is selected. The containing owner places the node; the operand keeps its interior.
        /// </summary>
        /// <example>At baseline 2 with default options:
        /// <code>
        /// // Before:
        ///         n
        ///             ++;
        /// // After (Changed = true):
        ///         n++;
        /// // Before:
        ///         n // keep
        ///         --;
        /// // After (Changed = true; the comment protects the separation):
        ///         n // keep
        ///             --;
        /// // Before and after (unchanged: the chain places its hop):
        ///         items
        ///             !.Next;
        /// </code></example>
        internal (PostfixUnaryExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            indentationWalker.GetInContext(node).StartsAccessChainHop()
                ? (node, false)
                : node.ReformatUnaryOperandBoundary(
                    static current => (current.Operand, current.OperatorToken),
                    InlineSeparator.None,
                    indentationWalker.GetIndentCount(node),
                    options,
                    newLine,
                    cancellationToken
                );

        /// <summary>
        /// Predicts whether this postfix expression will be multiline after formatting: protective trivia or a chain
        /// hop keeps its operator separated, or the operand will be multiline through its own formatting. A
        /// whitespace-only break joins.
        /// </summary>
        /// <example><c>n</c> / <c>++</c>: false. <c>n // keep</c> / <c>--</c>: true.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            (
                node.StartsAccessChainHop()
                    ? node.HasMultilineSpan(cancellationToken)
                    : ((SyntaxNodeOrToken)node.Operand).StaysSeparatedFrom(node.OperatorToken, cancellationToken)
            )
            || node.Operand.WillBeMultiline(options, indentationWalker, cancellationToken);

        /// <summary>
        /// Tells whether this is a <c>!</c> whose member access forms the next chain hop, so the access chain places
        /// it.
        /// </summary>
        /// <example><c>items!.Next</c>: true. <c>items!</c> as an argument, or <c>n++</c>: false.</example>
        private bool StartsAccessChainHop() =>
            node.IsKind(SyntaxKind.SuppressNullableWarningExpression)
            && node.Parent is MemberAccessExpressionSyntax access
            && access.Expression == node;
    }

    extension(PostfixUnaryExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this postfix expression's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// n  ++
        /// // After:
        /// n++
        /// ]]></code></example>
        internal (PostfixUnaryExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this postfix expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Operand) => InlineSeparator.None,
                _ => null
            };
    }
}
