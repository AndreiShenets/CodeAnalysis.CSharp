using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SlicePatternSyntaxExtensions
{
    extension(SlicePatternSyntax node)
    {
        /// <summary>
        /// Joins a whitespace-only break between <c>..</c> and its pattern with one space; protective trivia keeps the
        /// pattern on its own line at the slice's baseline + 1 with structural gaps removed. A bare <c>..</c> has no
        /// boundary. No width-driven break is selected. The containing list places the slice; the pattern keeps its
        /// interior.
        /// </summary>
        /// <example>At baseline 2 with default options:
        /// <code>
        /// // Before:
        ///         bool a = items is [1, ..
        ///             var rest];
        /// // After (Changed = true):
        ///         bool a = items is [1, .. var rest];
        /// </code></example>
        internal (SlicePatternSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.Pattern is null
                ? (node, false)
                : node.ReformatUnaryOperandBoundary(
                    static current => (current.DotDotToken, current.Pattern),
                    InlineSeparator.Space,
                    indentationWalker.GetIndentCount(node),
                    options,
                    newLine,
                    cancellationToken
                );

        /// <summary>
        /// Predicts whether this slice will be multiline after formatting: protective trivia keeps its pattern
        /// separated, or the pattern will be multiline through its own formatting.
        /// </summary>
        /// <example><c>..</c> / <c>var rest</c>: false. <c>.. // keep</c> / <c>var rest</c>: true.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.Pattern is { } pattern
            && (
                ((SyntaxNodeOrToken)node.DotDotToken).StaysSeparatedFrom(pattern, cancellationToken)
                || pattern.WillBeMultiline(options, indentationWalker, cancellationToken)
            );
    }

    extension(SlicePatternSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this slice pattern's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// ..var rest
        /// // After:
        /// .. var rest
        /// ]]></code></example>
        internal (SlicePatternSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this slice pattern's direct parts; <see langword="null"/>
        /// keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.DotDotToken) => InlineSeparator.Space,
                _ => null
            };
    }
}
