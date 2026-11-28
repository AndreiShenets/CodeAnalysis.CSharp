using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class WhenClauseSyntaxExtensions
{
    extension(WhenClauseSyntax node)
    {
        /// <summary>
        /// Places the condition start relative to the clause baseline W. A multiline or predicted-multiline
        /// condition starts its own line at W + 1; an authored or guarded break also uses W + 1 with gaps removed.
        /// Otherwise the condition stays inline with its spacing. <c>when</c> is narrower than one indentation
        /// level, so width never breaks after it. The host places the clause start; the condition interior stays
        /// with its owner.
        /// </summary>
        /// <example>With clause level 3:
        /// <code>
        /// // Before:
        ///             when value &gt; 9
        ///                 || value &lt; 15
        /// // After (the condition interior is unchanged):
        ///             when
        ///                 value &gt; 9
        ///                 || value &lt; 15
        /// </code>
        /// <c>when   a &gt; 99</c> is unchanged.
        /// </example>
        internal (WhenClauseSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            bool conditionMultiline =
                node.Condition.HasMultilineSpan(cancellationToken)
                || node.Condition.WillBeMultiline(options, indentationWalker, cancellationToken);

            return node.ReformatBoundaries(
                [node.WhenKeyword, node.Condition],
                BoundaryLayout.Structural(indentCount + 1, breakRequired: conditionMultiline),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>
        /// Predicts whether this clause will be multiline after its own formatting: it already spans lines or its
        /// condition will. Read-only.
        /// </summary>
        /// <example>
        /// <c>when Run(() =&gt; { return true; })</c> returns true; <c>when x &gt; 0</c> returns false.
        /// </example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || node.Condition.WillBeMultiline(options, indentationWalker, cancellationToken);
    }

    extension(WhenClauseSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this when clause's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// when  b > 9
        /// // After:
        /// when b > 9
        /// ]]></code></example>
        internal (WhenClauseSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this when clause's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.WhenKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}
