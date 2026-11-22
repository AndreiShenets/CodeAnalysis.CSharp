using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class RelationalPatternSyntaxExtensions
{
    extension(RelationalPatternSyntax node)
    {
        /// <summary>
        /// Joins a whitespace-only break between the operator and its operand with one space; protective trivia keeps
        /// the operand on its own line at the relational pattern's baseline + 1 with structural gaps removed. No
        /// width-driven break is selected. The containing owner places the node; both parts keep their interiors.
        /// </summary>
        /// <example>At baseline 2 with default options:
        /// <code>
        /// // Before:
        ///         bool a = n is >
        ///             5;
        /// // After (Changed = true):
        ///         bool a = n is > 5;
        /// // Before:
        ///         return n is >= // keep
        ///         0;
        /// // After (Changed = true; the comment protects the separation):
        ///         return n is >= // keep
        ///             0;
        /// </code></example>
        internal (RelationalPatternSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatUnaryOperandBoundary(
                static current => (current.OperatorToken, current.Expression),
                InlineSeparator.Space,
                indentationWalker.GetIndentCount(node),
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Predicts whether this relational pattern will be multiline after formatting: protective trivia keeps its
        /// operand separated, or the operand will be multiline through its own formatting. A whitespace-only break
        /// joins.
        /// </summary>
        /// <example>A whitespace-separated break: false. A comment-protected break: true.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            ((SyntaxNodeOrToken)node.OperatorToken).StaysSeparatedFrom(node.Expression, cancellationToken)
            || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken);
    }

    extension(RelationalPatternSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this relational pattern's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// >5
        /// // After:
        /// > 5
        /// ]]></code></example>
        internal (RelationalPatternSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this relational pattern's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OperatorToken) => InlineSeparator.Space,
                _ => null
            };
    }
}
