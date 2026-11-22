using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ThrowExpressionSyntaxExtensions
{
    extension(ThrowExpressionSyntax node)
    {
        /// <summary>
        /// Places a separated thrown value at the expression's baseline + 1 and removes structural gaps, as the throw
        /// statement does; authored <c>throw</c>/value separation stays and nothing joins. No width-driven break is
        /// selected. The containing owner places <c>throw</c>; the value keeps its interior.
        /// </summary>
        /// <example>At expression baseline 3 with default options:
        /// <code>
        /// // Before:
        ///             ?? throw
        ///
        ///                         new System.Exception();
        /// // After (Changed = true):
        ///             ?? throw
        ///                 new System.Exception();
        /// // Before and after (unchanged):
        ///             ?? throw new System.Exception();
        /// </code></example>
        internal (ThrowExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [node.ThrowKeyword, node.Expression],
                BoundaryLayout.Structural(indentationWalker.GetIndentCount(node) + 1, breakRequired: false),
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Predicts whether this throw expression will be multiline after formatting: an authored break keeps the value
        /// separated, or the value will be multiline through its own formatting.
        /// </summary>
        /// <example><c>throw null</c>: false. <c>throw</c> / <c>null</c>: true.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            !node.ThrowKeyword.Span.ConnectsOnTheSameLineWith(
                node.Expression.GetFirstToken().Span,
                node.SyntaxTree,
                cancellationToken
            )
            || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken);
    }

    extension(ThrowExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this throw expression's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// throw  null
        /// // After:
        /// throw null
        /// ]]></code></example>
        internal (ThrowExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this throw expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.ThrowKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}
