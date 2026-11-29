using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class StackAllocArrayCreationExpressionSyntaxExtensions
{
    extension(StackAllocArrayCreationExpressionSyntax node)
    {
        /// <summary>
        /// Formats the <c>stackalloc</c> / type boundary and initializer placement at stackalloc baseline B. A
        /// whitespace-only break joins with one space; a comment-protected type stays at B + 1 with gaps removed.
        /// <c>{</c> then follows <see cref="InitializerHostExtensions"/> placement, predicted on the original
        /// node. Type and initializer interiors stay with their owners; no width reduction is owned.
        /// </summary>
        /// <example>At baseline 2:
        /// <code>
        /// // Before:
        ///         stackalloc
        ///
        ///             int[3]
        ///         stackalloc // keep
        ///         int[] { }
        /// // After:
        ///         stackalloc int[3]
        ///         stackalloc // keep
        ///             int[]
        ///         { }
        /// // Before and after (unchanged):
        ///         stackalloc int[] { 1, 2 }
        /// </code></example>
        internal (StackAllocArrayCreationExpressionSyntax Node, bool Changed) ReformatLayout(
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

            (StackAllocArrayCreationExpressionSyntax result, bool typeChanged) =
                node.ReformatHeaderBoundary(
                    node.StackAllocKeyword,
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
        /// parts, or its type or initializer will be multiline. Read-only.
        /// </summary>
        /// <example><c>stackalloc int[] { 1, 2 }</c> returns false at default width.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken);
    }

    extension(StackAllocArrayCreationExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this stack alloc array creation expression's own parts to the separators of
        /// Roslyn's default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own
        /// owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// stackalloc  int[]  { 1 }
        /// // After:
        /// stackalloc int[] { 1 }
        /// ]]></code></example>
        internal (StackAllocArrayCreationExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this stack alloc array creation expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.StackAllocKeyword) => InlineSeparator.Space,
                _ when left.Is(node.Type) => InlineSeparator.Space,
                _ => null
            };
    }
}
