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
        /// Formats the <c>with</c> keyword and initializer placement at the expression baseline B. After a
        /// multiline receiver, or one that will become multiline, <c>with</c> starts its own line at B. After a
        /// single-line receiver, an authored or guarded break before <c>with</c> is kept and <c>with</c> continues
        /// at B + 1. Gaps before <c>with</c> are removed. A separated <c>with</c> makes the header multiline, so
        /// <c>{</c> follows on its own line at the <c>with</c> line's baseline; otherwise <c>{</c> follows
        /// <see cref="InitializerHostExtensions"/> placement at B. Receiver and initializer interiors stay with
        /// their owners.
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
        ///         with
        ///         { }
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
                keywordIndentCount =
                    receiverMultiline
                        ? indentCount
                        : indentCount + 1;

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
                    initializerMultiline,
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
            node.HasMultilineSpan(cancellationToken)
            || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken)
            || node.Initializer.WillBeMultiline(options, indentationWalker, cancellationToken);
    }
}
