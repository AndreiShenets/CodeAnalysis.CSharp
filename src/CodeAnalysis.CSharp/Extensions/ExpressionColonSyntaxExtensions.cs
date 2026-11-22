using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ExpressionColonSyntaxExtensions
{
    extension(ExpressionColonSyntax node)
    {
        /// <summary>
        /// Joins a whitespace-only break before <c>:</c> with no separator; protective trivia keeps the <c>:</c> on its
        /// own line at the expression colon's baseline + 1 with structural gaps removed. No width-driven break is
        /// selected. The containing owner places the node; both parts keep their interiors.
        /// </summary>
        /// <example>At baseline 2 with default options:
        /// <code>
        /// // Before:
        ///         bool a = c is { Inner.Length
        ///             : 0 };
        /// // After (Changed = true):
        ///         bool a = c is { Inner.Length: 0 };
        /// </code></example>
        internal (ExpressionColonSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatUnaryOperandBoundary(
                static current => (current.Expression, current.ColonToken),
                InlineSeparator.None,
                indentationWalker.GetIndentCount(node),
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Predicts whether this expression colon will be multiline after formatting: only protective trivia keeps
        /// <c>:</c> separated, since a whitespace-only break joins; a multiline name stays multiline.
        /// </summary>
        /// <example><c>value</c> / <c>:</c>: false. <c>value // keep</c> / <c>:</c>: true.</example>
        internal bool WillBeMultiline(CancellationToken cancellationToken) =>
            ((SyntaxNodeOrToken)node.Expression).StaysSeparatedFrom(node.ColonToken, cancellationToken)
            || node.Expression.HasMultilineSpan(cancellationToken);
    }

    extension(ExpressionColonSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this expression colon's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// Inner.Length :
        /// // After:
        /// Inner.Length:
        /// ]]></code></example>
        internal (ExpressionColonSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this expression colon's direct parts;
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
