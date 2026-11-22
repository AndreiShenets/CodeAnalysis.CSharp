#if ROSLYN_5_12_OR_GREATER
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class WithElementSyntaxExtensions
{
    extension(WithElementSyntax node)
    {
        /// <summary>
        /// Formats the <c>with</c>/<c>(</c> boundary of a collection argument element. A whitespace-only break,
        /// including blank lines, joins with no separator; inline spacing stays. Protective trivia keeps the opener
        /// on its own line at the element's baseline + 1, with structural gaps removed. No width-driven break is
        /// selected. The collection places <c>with</c>; the argument list keeps its interior.
        /// </summary>
        /// <example>At element baseline 3 with default options:
        /// <code>
        /// // Before:
        ///             with
        ///
        ///             (capacity: 10)
        /// // After:
        ///             with(capacity: 10)
        /// // Before:
        ///             with // guard
        ///
        ///             (capacity: 10)
        /// // After (the comment protects the separation):
        ///             with // guard
        ///                 (capacity: 10)
        /// // Before and after (unchanged):
        ///             with  (capacity: 10)
        /// </code></example>
        internal (WithElementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                node.WithKeyword.JoinWhitespaceOnlyBoundary(node.ArgumentList, default, cancellationToken);

            WithElementSyntax result =
                joined
                    ? node.Update(
                        node.WithKeyword.WithTrailingTrivia(trailing),
                        node.ArgumentList.WithLeadingTrivia(leading)
                    )
                    : node;

            (result, bool openerChanged) =
                result.ReformatBoundaries(
                    [result.WithKeyword, result.ArgumentList],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, joined || openerChanged);
        }

        /// <summary>
        /// Predicts whether this element will be multiline after formatting: protective trivia keeps its opener
        /// separated, or its argument list will be multiline through its own formatting. A whitespace-only break
        /// joins. Read-only.
        /// </summary>
        /// <example>
        /// <c>with(capacity: 10)</c> and a whitespace-separated <c>with</c> / <c>(capacity: 10)</c>: false.
        /// <c>with // guard</c> / <c>(capacity: 10)</c>: true. <c>with(capacity: M(x =&gt; { return x; }))</c>: true,
        /// as the argument list will become multiline.
        /// </example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            bool separated =
                !node.WithKeyword.Span.ConnectsOnTheSameLineWith(
                    node.ArgumentList.OpenParenToken.Span,
                    node.SyntaxTree,
                    cancellationToken
                );

            (_, _, bool joinable) =
                node.WithKeyword.JoinWhitespaceOnlyBoundary(node.ArgumentList, default, cancellationToken);

            return (separated && !joinable)
                || node.ArgumentList.WillBeMultiline(options, indentationWalker, cancellationToken);
        }
    }

    extension(WithElementSyntax node)
    {
        /// <summary>
        /// Sets the inline gap between this with element's keyword and argument list to the separator of Roslyn's
        /// default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// with  (1)
        /// // After:
        /// with(1)
        /// ]]></code></example>
        internal (WithElementSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this with element's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.WithKeyword) => InlineSeparator.None,
                _ => null
            };
    }
}
#endif
