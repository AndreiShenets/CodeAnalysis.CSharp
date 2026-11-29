using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class WithExpressionSyntaxExtensions
{
    extension(WithExpressionSyntax node)
    {
        /// <summary>
        /// Formats the <c>with</c> keyword and initializer placement relative to the expression baseline B. A
        /// multiline receiver, or one that will become multiline, moves <c>with</c> to its own line; an authored
        /// or guarded break before <c>with</c> is kept. A line-leading <c>with</c> continues at B + 1, whatever
        /// the receiver, and gaps before it are removed. It makes the header multiline, so <c>{</c> follows on
        /// its own line at B + 1; otherwise <c>{</c> follows <see cref="InitializerHostExtensions"/> placement at
        /// B. Receiver and initializer interiors stay with their owners.
        /// </summary>
        /// <example>At baseline 2:
        /// <code>
        /// // Before:
        ///         Create(
        ///             1
        ///         ) with { }
        /// // After:
        ///         Create(
        ///             1
        ///         )
        ///             with
        ///             { }
        /// // Before:
        ///         Seed
        ///
        ///                 with { }
        /// // After:
        ///         Seed
        ///             with
        ///             { }
        /// // Before and after (unchanged):
        ///         seed with { A = 1 }
        /// </code></example>
        internal (WithExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);
            bool initializerMultiline = node.Initializer.WillBeMultiline(options, indentationWalker, cancellationToken);
            bool receiverMultiline = node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken);

            bool keywordSeparated =
                !node.Expression
                    .GetLastToken()
                    .Span.ConnectsOnTheSameLineWith(node.WithKeyword.Span, node.SyntaxTree, cancellationToken);

            WithExpressionSyntax result = node;
            bool keywordChanged = false;
            uint keywordIndentCount = indentCount;

            if (receiverMultiline || keywordSeparated)
            {
                keywordIndentCount = indentCount + 1;

                (result, keywordChanged) =
                    node.ReformatBoundaries(
                        [node.Expression, node.WithKeyword],
                        BoundaryLayout.Structural(keywordIndentCount, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            (result, bool initializerChanged) =
                result.ReformatInitializerPlacement(
                    result.Initializer,
                    keywordIndentCount,
                    initializerMultiline || receiverMultiline,
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, keywordChanged || initializerChanged);
        }

        /// <summary>
        /// Predicts whether this expression will be multiline after formatting: it already spans lines, or its
        /// receiver or initializer will. Read-only.
        /// </summary>
        /// <example><c>seed with { A = 1, B = 2, C = 3, D = 4 }</c> returns true; <c>seed with { A = 1 }</c>
        /// returns false.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken)
            || node.Initializer.WillBeMultiline(options, indentationWalker, cancellationToken);
    }

    extension(WithExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this with expression's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// Seed  with  { A = 1 }
        /// // After:
        /// Seed with { A = 1 }
        /// ]]></code></example>
        internal (WithExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this with expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Expression) => InlineSeparator.Space,
                _ when left.Is(node.WithKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}
