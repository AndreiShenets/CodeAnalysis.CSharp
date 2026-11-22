using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class FunctionPointerUnmanagedCallingConventionListSyntaxExtensions
{
    extension(FunctionPointerUnmanagedCallingConventionListSyntax node)
    {
        /// <summary>
        /// Formats an unmanaged calling-convention list at baseline B, the level of the code leading the <c>[</c>
        /// line: entries, commas and interior comments use B + 1, <c>]</c> uses B. An authored multiline list chops,
        /// joining whitespace-only comma breaks and removing gaps. There is no width step: the signature list to its
        /// right reduces width instead. The convention places <c>[</c>.
        /// </summary>
        /// <example>At field level 1:
        /// <code><![CDATA[
        /// // Before:
        ///     delegate* unmanaged[Cdecl
        ///
        ///         , SuppressGCTransition]<int, void> callback;
        /// // After:
        ///     delegate* unmanaged[
        ///         Cdecl,
        ///         SuppressGCTransition
        ///     ]<int, void> callback;
        /// // Before and after (unchanged, even when overlong):
        ///     delegate* unmanaged[ Cdecl ,  SuppressGCTransition ]<int, void> spaced;
        /// ]]></code></example>
        internal (FunctionPointerUnmanagedCallingConventionListSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node.CloseBracketToken);
            bool expanded = node.WillBeMultiline(options, indentationWalker, cancellationToken);

            (FunctionPointerUnmanagedCallingConventionListSyntax result, bool joined) =
                node.JoinCommas(cancellationToken);

            (result, bool normalized) =
                result.ReformatSeparatedListBoundaries(
                    result.OpenBracketToken,
                    result.CallingConventions.GetWithSeparators(),
                    result.CloseBracketToken,
                    options,
                    indentCount,
                    expanded,
                    newLine,
                    cancellationToken
                );

            return (result, joined || normalized);
        }

        /// <summary>
        /// Whether this list is authored multiline, so it will be multiline after its own formatting: a break
        /// remains at an owned boundary. Read-only.
        /// </summary>
        /// <example>
        /// <code>
        /// [Cdecl, SuppressGCTransition]    // false
        /// [Cdecl,
        ///     SuppressGCTransition]        // true
        /// </code></example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsAuthoredMultiline(
                node.OpenBracketToken,
                node.CallingConventions.GetWithSeparators(),
                node.CloseBracketToken,
                options,
                indentationWalker,
                cancellationToken
            );

        /// <summary>
        /// Joins whitespace-only breaks before commas without a separator; comment-guarded commas stay.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// [Cdecl
        ///     , SuppressGCTransition]
        /// // After this operation only:
        /// [Cdecl, SuppressGCTransition]
        /// </code></example>
        private (FunctionPointerUnmanagedCallingConventionListSyntax Node, bool Changed) JoinCommas(
            CancellationToken cancellationToken
        )
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            for (int index = 0; index < node.CallingConventions.SeparatorCount; index++)
            {
                SyntaxToken previous = node.CallingConventions[index].GetLastToken();
                SyntaxToken comma = node.CallingConventions.GetSeparator(index);

                (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                    previous.JoinWhitespaceOnlyBoundary(comma, default, cancellationToken);

                if (changed)
                {
                    replacements[previous] = previous.WithTrailingTrivia(trailing);
                    replacements[comma] = comma.WithLeadingTrivia(leading);
                }
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
        }
    }

    extension(FunctionPointerUnmanagedCallingConventionListSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this function pointer unmanaged calling convention list's own parts to the
        /// separators of Roslyn's default C# formatter. Other gaps keep their authored spacing; child interiors belong
        /// to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [ Cdecl ,  SuppressGCTransition ]
        /// // After:
        /// [Cdecl, SuppressGCTransition]
        /// ]]></code></example>
        internal (FunctionPointerUnmanagedCallingConventionListSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this function pointer unmanaged calling convention list's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OpenBracketToken) => InlineSeparator.None,
                _ when left.IsIn(node.CallingConventions) => InlineSeparator.None,
                _ when left.IsSeparatorOf(node.CallingConventions) => InlineSeparator.Space,
                _ => null
            };
    }
}
