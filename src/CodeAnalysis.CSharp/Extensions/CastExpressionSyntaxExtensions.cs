using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class CastExpressionSyntaxExtensions
{
    extension(CastExpressionSyntax node)
    {
        /// <summary>
        /// Joins a whitespace-only break between the operator and its operand with no separator; protective trivia
        /// keeps the operand on its own line at the cast expression's baseline + 1 with structural gaps removed. No
        /// width-driven break is selected. The containing owner places the node; both parts keep their interiors.
        /// </summary>
        /// <example>At baseline 2 with default options:
        /// <code>
        /// // Before:
        ///         int x = (int)
        ///             o;
        /// // After (Changed = true):
        ///         int x = (int)o;
        /// // Before:
        ///         return (long) // keep
        ///         x;
        /// // After (Changed = true; the comment protects the separation):
        ///         return (long) // keep
        ///             x;
        /// </code></example>
        internal (CastExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatUnaryOperandBoundary(
                static current => (current.CloseParenToken, current.Expression),
                InlineSeparator.None,
                indentationWalker.GetIndentCount(node),
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Predicts whether this cast expression will be multiline after formatting: protective trivia keeps its
        /// operand separated, or the operand will be multiline through its own formatting. A whitespace-only break
        /// joins.
        /// </summary>
        /// <example>A whitespace-separated break: false. A comment-protected break: true.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            ((SyntaxNodeOrToken)node.CloseParenToken).StaysSeparatedFrom(node.Expression, cancellationToken)
            || node.Type.WillBeMultiline(options, indentationWalker, cancellationToken)
            || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken);
    }

    extension(CastExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this cast expression's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// ( int ) o
        /// // After:
        /// (int)o
        /// ]]></code></example>
        internal (CastExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this cast expression's direct parts; <see langword="null"/>
        /// keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ when left.Is(node.Type) => InlineSeparator.None,
                _ when left.Is(node.CloseParenToken) => InlineSeparator.None,
                _ => null
            };
    }
}
