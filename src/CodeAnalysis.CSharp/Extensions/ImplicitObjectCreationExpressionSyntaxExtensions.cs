using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ImplicitObjectCreationExpressionSyntaxExtensions
{
    extension(ImplicitObjectCreationExpressionSyntax node)
    {
        /// <summary>
        /// Formats a target-typed creation's <c>new</c> / <c>(</c> boundary and initializer placement at creation
        /// baseline B. A whitespace-only break joins with no separator; inline spacing stays. A comment-protected
        /// <c>(</c> stays one level beyond the <c>new</c> line. <c>{</c> then follows
        /// <see cref="InitializerHostExtensions"/> placement. Argument-list and initializer interiors stay with
        /// their owners.
        /// </summary>
        /// <example>At baseline 2:
        /// <code>
        /// // Before:
        ///         new
        ///             (1, 2)
        ///         new() {
        ///             A = 1
        ///         }
        /// // After:
        ///         new(1, 2)
        ///         new()
        ///         {
        ///             A = 1
        ///         }
        /// // Before and after (unchanged):
        ///         new (1, 2)
        /// </code></example>
        internal (ImplicitObjectCreationExpressionSyntax Node, bool Changed) ReformatLayout(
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

            (ImplicitObjectCreationExpressionSyntax result, bool argumentsChanged) =
                node.ReformatHeaderBoundary(
                    node.NewKeyword,
                    node.ArgumentList,
                    default,
                    indentationWalker.GetIndentCount(node.ArgumentList),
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

            return (result, argumentsChanged || initializerChanged);
        }

        /// <summary>
        /// Predicts whether this creation will be multiline after formatting: it already spans lines, or its
        /// argument list or initializer will. Read-only.
        /// </summary>
        /// <example><c>new(() =&gt; { return 1; })</c> returns true; <c>new(1)</c> returns false.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || node.ArgumentList.WillBeMultiline(options, indentationWalker, cancellationToken)
            || (node.Initializer?.WillBeMultiline(options, indentationWalker, cancellationToken) ?? false);
    }

    extension(ImplicitObjectCreationExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this implicit object creation expression's own parts to the separators of
        /// Roslyn's default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own
        /// owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// new ()  { }
        /// // After:
        /// new() { }
        /// ]]></code></example>
        internal (ImplicitObjectCreationExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this implicit object creation expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.NewKeyword) => InlineSeparator.None,
                _ when left.Is(node.ArgumentList) => InlineSeparator.Space,
                _ => null
            };
    }
}
