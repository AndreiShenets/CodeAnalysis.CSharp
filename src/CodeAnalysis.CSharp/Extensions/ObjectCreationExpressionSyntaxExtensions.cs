using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ObjectCreationExpressionSyntaxExtensions
{
    extension(ObjectCreationExpressionSyntax node)
    {
        /// <summary>
        /// Formats an explicit creation's header boundaries and initializer placement at creation baseline B.
        /// A whitespace-only break joins <c>new</c> and the type with one space, and the type and <c>(</c> with no
        /// separator. A comment-protected type stays at B + 1; a protected <c>(</c> stays one level beyond the line
        /// where the type ends. <c>{</c> then follows <see cref="InitializerHostExtensions"/> placement.
        /// Type, argument-list and initializer interiors stay with their owners.
        /// </summary>
        /// <example>At baseline 2:
        /// <code>
        /// // Before:
        ///         new
        ///
        ///             P(1) {
        ///             A = 2
        ///         }
        /// // After:
        ///         new P(1)
        ///         {
        ///             A = 2
        ///         }
        /// // Before and after (unchanged):
        ///         new // keep
        ///             P(1)
        /// </code></example>
        /// <remarks>When the argument list will be multiline, the type is recorded so width checks inside it measure
        /// only up to <c>(</c>; see <see cref="PredictedArgumentBreakExtensions"/>.</remarks>
        internal (ObjectCreationExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.ContainsDiagnostics)
            {
                return (node, false);
            }

            (ObjectCreationExpressionSyntax result, bool changed) =
                node.ReformatOwnedLayout(options, indentationWalker, newLine, cancellationToken);

            node.ArgumentList?.RecordPredictedBreakAfter(
                result.Type,
                options,
                indentationWalker,
                cancellationToken
            );

            return (result, changed);
        }

        private (ObjectCreationExpressionSyntax Node, bool Changed) ReformatOwnedLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            bool initializerMultiline =
                node.Initializer?.WillBeMultiline(options, indentationWalker, cancellationToken) ?? false;

            uint argumentIndentCount =
                node.ArgumentList is { } list
                    ? indentationWalker.GetIndentCount(list)
                    : 0u;

            (ObjectCreationExpressionSyntax result, bool typeChanged) =
                node.ReformatHeaderBoundary(
                    node.NewKeyword,
                    node.Type,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    indentCount + 1,
                    options,
                    newLine,
                    cancellationToken
                );

            bool argumentsChanged = false;

            if (result.ArgumentList is { } arguments)
            {
                (result, argumentsChanged) =
                    result.ReformatHeaderBoundary(
                        result.Type.GetLastToken(),
                        arguments,
                        default,
                        argumentIndentCount,
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            (result, bool initializerChanged) =
                result.ReformatInitializerPlacement(
                    result.Initializer,
                    indentCount,
                    initializerMultiline,
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, typeChanged || argumentsChanged || initializerChanged);
        }

        /// <summary>
        /// Predicts whether this creation will be multiline after formatting: it already spans lines, or its
        /// argument list or initializer will. Read-only.
        /// </summary>
        /// <example><c>new P(() =&gt; { return 1; })</c> returns true; <c>new P(1)</c> returns false.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.HasMultilineSpan(cancellationToken)
            || (node.ArgumentList?.WillBeMultiline(options, indentationWalker, cancellationToken) ?? false)
            || (node.Initializer?.WillBeMultiline(options, indentationWalker, cancellationToken) ?? false);
    }
}
