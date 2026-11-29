using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ArrayCreationExpressionSyntaxExtensions
{
    extension(ArrayCreationExpressionSyntax node)
    {
        /// <summary>
        /// Formats the <c>new</c> / type boundary and initializer placement at creation baseline B. A
        /// whitespace-only break joins with one space; a comment-protected type stays at B + 1 with gaps removed.
        /// <c>{</c> then follows <see cref="InitializerHostExtensions"/> placement, predicted on the original
        /// node. Type and initializer interiors stay with their owners; no width reduction is owned.
        /// </summary>
        /// <example>At baseline 2:
        /// <code>
        /// // Before:
        ///         new
        ///
        ///             int[3]
        ///         new // keep
        ///         int[] { }
        /// // After:
        ///         new int[3]
        ///         new // keep
        ///             int[]
        ///         { }
        /// // Before and after (unchanged):
        ///         new int[] { 1, 2 }
        /// </code></example>
        internal (ArrayCreationExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            bool initializerMultiline =
                (node.Initializer?.WillBeMultiline(options, indentationWalker, cancellationToken) ?? false)
                || node.HasHeaderPartThatWillBeMultiline(node.Initializer, options, indentationWalker, cancellationToken);

            (ArrayCreationExpressionSyntax result, bool typeChanged) =
                node.ReformatHeaderBoundary(
                    node.NewKeyword,
                    node.Type,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    indentCount + 1,
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool initializerChanged) =
                result.ReformatInitializerPlacement(
                    result.Initializer,
                    indentCount,
                    initializerMultiline,
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, typeChanged || initializerChanged);
        }

        /// <summary>
        /// Predicts whether this creation will be multiline after formatting: a break remains between its own
        /// parts, its type or initializer will be multiline, or its current layout places the initializer below the
        /// header. Read-only.
        /// </summary>
        /// <example><c>new int[] { 1, 2 }</c> returns false at default width; <c>new int[⏎] { 1 }</c> returns
        /// true.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || (node.Initializer is { } initializer && node.PlacesInitializerBelowHeader(initializer, cancellationToken));
    }

    extension(ArrayCreationExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this array creation expression's own parts to the separators of Roslyn's
        /// default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// new  int[]  { 1 }
        /// // After:
        /// new int[] { 1 }
        /// ]]></code></example>
        internal (ArrayCreationExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this array creation expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.NewKeyword) => InlineSeparator.Space,
                _ when left.Is(node.Type) => InlineSeparator.Space,
                _ => null
            };
    }
}
