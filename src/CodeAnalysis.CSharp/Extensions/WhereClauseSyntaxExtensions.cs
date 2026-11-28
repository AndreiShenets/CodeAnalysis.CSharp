using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class WhereClauseSyntaxExtensions
{
    extension(WhereClauseSyntax node)
    {
        /// <summary>
        /// Places the condition after <c>where</c>: a multiline condition or an overlong <c>where</c> line starts
        /// it one level past the clause baseline; a separated condition keeps its line without structural gaps.
        /// </summary>
        /// <example>With max_line_length = 30, at baseline 3:
        /// <code>
        /// // Before:
        /// where item > 100000
        /// // After:
        /// where
        ///     item > 100000
        /// </code></example>
        internal (WhereClauseSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.PlaceKeywordOperand(
                node.WhereKeyword,
                node.Condition,
                options,
                indentationWalker,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Predicts whether this clause will be multiline after formatting: it is multiline now or its condition
        /// will be.
        /// </summary>
        /// <example><c>where item > 0</c>: false.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || node.Condition.WillBeMultiline(options, indentationWalker, cancellationToken);
    }

    extension(WhereClauseSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this where clause's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// where  item > 0
        /// // After:
        /// where item > 0
        /// ]]></code></example>
        internal (WhereClauseSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this where clause's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.WhereKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}
