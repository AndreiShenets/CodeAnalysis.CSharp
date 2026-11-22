using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class RangeExpressionSyntaxExtensions
{
    extension(RangeExpressionSyntax node)
    {
        /// <summary>
        /// Joins whitespace-only breaks on both sides of <c>..</c> with no separator; protective trivia keeps the
        /// following part on its own line at the range's baseline + 1 with structural gaps removed. Omitted operands
        /// have no boundary. No width-driven break is selected. The containing owner places the range; the operands
        /// keep their interiors.
        /// </summary>
        /// <example>At baseline 2 with default options:
        /// <code>
        /// // Before:
        ///         System.Range a = start
        ///             ..
        ///                 end;
        /// // After (Changed = true):
        ///         System.Range a = start..end;
        /// // Before:
        ///         return start // keep
        ///         ..end;
        /// // After (Changed = true; the comment protects the separation):
        ///         return start // keep
        ///             ..end;
        /// </code></example>
        internal (RangeExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);
            RangeExpressionSyntax result = node;
            bool leftChanged = false;
            bool rightChanged = false;

            if (result.LeftOperand is not null)
            {
                (result, leftChanged) =
                    result.ReformatUnaryOperandBoundary(
                        static current => (current.LeftOperand, current.OperatorToken),
                        InlineSeparator.None,
                        indentCount,
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            if (result.RightOperand is not null)
            {
                (result, rightChanged) =
                    result.ReformatUnaryOperandBoundary(
                        static current => (current.OperatorToken, current.RightOperand),
                        InlineSeparator.None,
                        indentCount,
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            return (result, leftChanged || rightChanged);
        }

        /// <summary>
        /// Predicts whether this range will be multiline after formatting: protective trivia keeps a side of <c>..</c>
        /// separated, or an operand will be multiline through its own formatting.
        /// </summary>
        /// <example><c>start</c> / <c>..end</c>: false. <c>start // keep</c> / <c>..end</c>: true.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            (
                node.LeftOperand is { } left
                && (
                    ((SyntaxNodeOrToken)left).StaysSeparatedFrom(node.OperatorToken, cancellationToken)
                    || left.WillBeMultiline(options, indentationWalker, cancellationToken)
                )
            )
            || (
                node.RightOperand is { } right
                && (
                    ((SyntaxNodeOrToken)node.OperatorToken).StaysSeparatedFrom(right, cancellationToken)
                    || right.WillBeMultiline(options, indentationWalker, cancellationToken)
                )
            );
    }

    extension(RangeExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this range's own parts to the separators of Roslyn's default C# formatter.
        /// Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// start .. end
        /// // After:
        /// start..end
        /// ]]></code></example>
        internal (RangeExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this range's direct parts; <see langword="null"/> keeps the
        /// authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.LeftOperand) => InlineSeparator.None,
                _ when left.Is(node.OperatorToken) => InlineSeparator.None,
                _ => null
            };
    }
}
