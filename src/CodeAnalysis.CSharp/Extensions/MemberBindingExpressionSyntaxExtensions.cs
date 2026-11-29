using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class MemberBindingExpressionSyntaxExtensions
{
    extension(MemberBindingExpressionSyntax node)
    {
        /// <summary>
        /// Formats the binding's only owned boundary, between its dot and name. A whitespace-only break joins with
        /// no separator; a protected name stays on its own line at the level of the line holding the dot, with gaps
        /// removed. The conditional access places the binding after <c>?</c>; inline spacing is preserved.
        /// </summary>
        /// <example>With the <c>?.</c> line at level 3:
        /// <code>
        /// // Before:
        ///             items?.
        ///                 FilterBy(value)
        ///             items?. // keep
        ///                     FilterBy(value)
        /// // After:
        ///             items?.FilterBy(value)
        ///             items?. // keep
        ///             FilterBy(value)
        /// </code></example>
        internal (MemberBindingExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatHopName(
                node.OperatorToken,
                node.Name,
                indentationWalker.GetIndentCount(indentationWalker.GetInContext(node).Name),
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Predicts whether this binding will be multiline after formatting: protective trivia keeps its name below
        /// the dot, or the name will be multiline. A whitespace-only dot / name break joins. Read-only.
        /// </summary>
        /// <example><c>.</c> / <c>Length</c>: false. <c>. // keep</c> / <c>Length</c>: true.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            ((SyntaxNodeOrToken)node.OperatorToken).StaysSeparatedFrom(node.Name, cancellationToken)
            || node.Name.WillBeMultiline(options, indentationWalker, cancellationToken);
    }

    extension(MemberBindingExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this member binding expression's own parts to the separators of Roslyn's
        /// default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// . X
        /// // After:
        /// .X
        /// ]]></code></example>
        internal (MemberBindingExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this member binding expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OperatorToken) => InlineSeparator.None,
                _ => null
            };
    }
}
