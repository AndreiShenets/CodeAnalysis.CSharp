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
        internal (ObjectCreationExpressionSyntax Node, bool Changed) ReformatLayout(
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
        /// Predicts whether this creation will be multiline after formatting: a break remains between its own
        /// parts, or its type, argument list or initializer will be multiline. Read-only.
        /// </summary>
        /// <example><c>new P(() =&gt; { return 1; })</c> returns true; <c>new P(1)</c> returns false.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken);
    }

    extension(ObjectCreationExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this object creation expression's own parts to the separators of Roslyn's
        /// default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// new  P ()  { }
        /// // After:
        /// new P() { }
        /// ]]></code></example>
        internal (ObjectCreationExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this object creation expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.NewKeyword) => InlineSeparator.Space,
                _ when left.Is(node.ArgumentList) => InlineSeparator.Space,
                _ when right.Is(node.ArgumentList) => InlineSeparator.None,
                _ when right.Is(node.Initializer) => InlineSeparator.Space,
                _ => null
            };
    }
}
