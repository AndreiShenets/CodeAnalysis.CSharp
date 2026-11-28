using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SelectClauseSyntaxExtensions
{
    extension(SelectClauseSyntax node)
    {
        /// <summary>
        /// Places the selection after <c>select</c>: a multiline selection or an overlong <c>select</c> line
        /// starts it one level past the clause baseline; a separated selection keeps its line without structural
        /// gaps.
        /// </summary>
        /// <example>At default options, with the clause at baseline 3:
        /// <code>
        /// // Before:
        /// select new
        /// {
        ///     Value = item
        /// }
        /// // After (the anonymous object reindents itself):
        /// select
        ///     new
        ///     {
        ///         Value = item
        ///     }
        /// </code></example>
        internal (SelectClauseSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.PlaceKeywordOperand(
                node.SelectKeyword,
                node.Expression,
                options,
                indentationWalker,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Predicts whether this clause will be multiline after formatting: it is multiline now or its selection
        /// will be.
        /// </summary>
        /// <example><c>select item</c>: false.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken);
    }

    extension(SelectClauseSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this select clause's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// select  g
        /// // After:
        /// select g
        /// ]]></code></example>
        internal (SelectClauseSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this select clause's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.SelectKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}
