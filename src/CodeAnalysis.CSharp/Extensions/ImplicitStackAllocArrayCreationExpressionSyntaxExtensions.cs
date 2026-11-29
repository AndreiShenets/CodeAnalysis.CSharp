using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ImplicitStackAllocArrayCreationExpressionSyntaxExtensions
{
    extension(ImplicitStackAllocArrayCreationExpressionSyntax node)
    {
        /// <summary>
        /// Formats the <c>stackalloc</c> / <c>[</c> and <c>[</c> / <c>]</c> boundaries and initializer placement
        /// at stackalloc baseline B. A whitespace-only break joins with no separator; inline spacing stays. A
        /// comment-protected <c>[</c> stays at B + 1 and a protected <c>]</c> at B, with gaps removed; standalone
        /// comments before <c>]</c> use B + 1. <c>{</c> then follows <see cref="InitializerHostExtensions"/>
        /// placement, predicted on the original node. The initializer interior stays with its owner.
        /// </summary>
        /// <example>At baseline 2:
        /// <code>
        /// // Before:
        ///         stackalloc
        ///             [] { 1 }
        ///         stackalloc[ // keep
        ///             ] { 1 }
        /// // After:
        ///         stackalloc[] { 1 }
        ///         stackalloc[ // keep
        ///         ] { 1 }
        /// // Before and after (unchanged):
        ///         stackalloc [] { 1, 2 }
        /// </code></example>
        internal (ImplicitStackAllocArrayCreationExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            bool initializerMultiline =
                node.Initializer.WillBeMultiline(options, indentationWalker, cancellationToken)
                || node.HasHeaderPartThatWillBeMultiline(node.Initializer, options, indentationWalker, cancellationToken);

            (ImplicitStackAllocArrayCreationExpressionSyntax result, bool openerChanged) =
                node.ReformatHeaderBoundary(
                    node.StackAllocKeyword,
                    node.OpenBracketToken,
                    default,
                    indentCount + 1,
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool closerChanged) =
                result.ReformatHeaderBoundary(
                    result.OpenBracketToken,
                    result.CloseBracketToken,
                    default,
                    indentCount,
                    options,
                    newLine,
                    cancellationToken,
                    commentIndentCount: indentCount + 1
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

            return (result, openerChanged || closerChanged || initializerChanged);
        }

        /// <summary>
        /// Predicts whether this creation will be multiline after formatting: it already spans lines, or its
        /// initializer will. Read-only.
        /// </summary>
        /// <example><c>stackalloc[] { 1, 2 }</c> returns false at default width.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || node.Initializer.WillBeMultiline(options, indentationWalker, cancellationToken);
    }

    extension(ImplicitStackAllocArrayCreationExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this implicit stack alloc array creation expression's own parts to the
        /// separators of Roslyn's default C# formatter. Other gaps keep their authored spacing; child interiors belong
        /// to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// stackalloc [ ]  { 1 }
        /// // After:
        /// stackalloc[] { 1 }
        /// ]]></code></example>
        internal (ImplicitStackAllocArrayCreationExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this implicit stack alloc array creation expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.StackAllocKeyword) => InlineSeparator.None,
                _ when left.Is(node.OpenBracketToken) => InlineSeparator.None,
                _ when left.Is(node.CloseBracketToken) => InlineSeparator.Space,
                _ => null
            };
    }
}
