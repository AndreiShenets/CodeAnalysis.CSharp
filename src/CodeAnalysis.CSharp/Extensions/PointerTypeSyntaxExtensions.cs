using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class PointerTypeSyntaxExtensions
{
    extension(PointerTypeSyntax node)
    {
        /// <summary>
        /// Formats the pointer type's owned element type / <c>*</c> boundary at type baseline B. A whitespace-only
        /// break joins with no separator; already-inline spacing stays. Protective trivia keeps <c>*</c> on its
        /// own line at B + 1, with gaps removed. A nested pointer owns only its own <c>*</c>; the element-type
        /// interior stays with its owner. There is no width step.
        /// </summary>
        /// <example>At field level 1:
        /// <code>
        /// // Before:
        ///     void
        ///     *
        ///
        ///     * first;
        ///     int // keep
        ///     * second;
        /// // After:
        ///     void** first;
        ///     int // keep
        ///         * second;
        /// // Before and after (unchanged):
        ///     int* spaced;
        /// </code></example>
        internal (PointerTypeSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatHeaderBoundary(
                node.ElementType.GetLastToken(),
                node.AsteriskToken,
                default,
                indentationWalker.GetIndentCount(node) + 1,
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Predicts whether this type will be multiline after formatting: a protected <c>*</c> break remains, or
        /// the element type will be multiline. Read-only.
        /// </summary>
        /// <example>
        /// <code>
        /// int
        ///     *             // false: the break joins
        /// int // keep
        ///     *             // true: the guarded break remains
        /// </code></example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.ElementType.GetLastToken().KeepsSeparatedFrom(node.AsteriskToken, cancellationToken)
            || node.ElementType.WillBeMultiline(options, indentationWalker, cancellationToken);
    }

    extension(PointerTypeSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this pointer type's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// C *
        /// // After:
        /// C*
        /// ]]></code></example>
        internal (PointerTypeSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this pointer type's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.ElementType) => InlineSeparator.None,
                _ => null
            };
    }
}
