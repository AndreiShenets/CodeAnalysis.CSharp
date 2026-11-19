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
                node.Initializer.WillBeMultiline(options, indentationWalker, cancellationToken);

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
            node.HasMultilineSpan(cancellationToken)
            || node.Initializer.WillBeMultiline(options, indentationWalker, cancellationToken);
    }
}
