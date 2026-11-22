using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class FunctionPointerCallingConventionSyntaxExtensions
{
    extension(FunctionPointerCallingConventionSyntax node)
    {
        /// <summary>
        /// Formats the convention's only owned boundary, between <c>managed</c> / <c>unmanaged</c> and the optional
        /// <c>[</c> of its unmanaged convention list, at convention baseline B. A whitespace-only break joins with no
        /// separator; already-inline spacing stays. Protective trivia keeps <c>[</c> on its own line at B + 1, with
        /// gaps removed. The function pointer places the keyword; the list interior stays with its owner.
        /// </summary>
        /// <example>At convention level 1:
        /// <code>
        /// // Before:
        ///     unmanaged
        ///         [Cdecl]
        ///     unmanaged // keep
        ///
        ///     [Cdecl]
        /// // After:
        ///     unmanaged[Cdecl]
        ///     unmanaged // keep
        ///         [Cdecl]
        /// // Before and after (unchanged):
        ///     unmanaged [Cdecl]
        /// </code></example>
        internal (FunctionPointerCallingConventionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.UnmanagedCallingConventionList is { } list
                ? node.ReformatHeaderBoundary(
                    node.ManagedOrUnmanagedKeyword,
                    list,
                    default,
                    indentationWalker.GetIndentCount(node) + 1,
                    options,
                    newLine,
                    cancellationToken
                )
                : (node, false);

        /// <summary>
        /// Predicts whether this convention will be multiline after formatting: a protected keyword / list break
        /// remains, or the list will be multiline. Read-only.
        /// </summary>
        /// <example>
        /// <code>
        /// unmanaged
        ///     [Cdecl]          // false: the break joins
        /// unmanaged // keep
        ///     [Cdecl]          // true
        /// </code></example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            if (node.UnmanagedCallingConventionList is not { } list)
            {
                return false;
            }

            SyntaxToken keyword = node.ManagedOrUnmanagedKeyword;

            bool separated =
                !keyword.Span.ConnectsOnTheSameLineWith(list.OpenBracketToken.Span, node.SyntaxTree, cancellationToken)
                && !keyword.JoinWhitespaceOnlyBoundary(list, default, cancellationToken).Changed;

            return separated || list.WillBeMultiline(options, indentationWalker, cancellationToken);
        }
    }

    extension(FunctionPointerCallingConventionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this function pointer calling convention's own parts to the separators of
        /// Roslyn's default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own
        /// owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// unmanaged [Cdecl]
        /// // After:
        /// unmanaged[Cdecl]
        /// ]]></code></example>
        internal (FunctionPointerCallingConventionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this function pointer calling convention's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.ManagedOrUnmanagedKeyword) => InlineSeparator.None,
                _ => null
            };
    }
}
