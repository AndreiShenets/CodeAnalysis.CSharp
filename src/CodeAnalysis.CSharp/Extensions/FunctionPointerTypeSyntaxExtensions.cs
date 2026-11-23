using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class FunctionPointerTypeSyntaxExtensions
{
    extension(FunctionPointerTypeSyntax node)
    {
        /// <summary>
        /// Formats the function pointer's owned boundaries at type baseline B: <c>delegate</c> / <c>*</c>,
        /// <c>*</c> / calling convention and <c>*</c> or convention / signature <c>&lt;</c>. A whitespace-only break
        /// joins, with one space before the convention and no separator elsewhere; already-inline spacing stays.
        /// Protective trivia keeps the following part on its own line at B + 1, with gaps removed. Convention and
        /// signature interiors stay with their owners; there is no width step.
        /// </summary>
        /// <example>At field level 1:
        /// <code><![CDATA[
        /// // Before:
        ///     delegate
        ///         *
        ///
        ///     managed
        ///         <int, void> joined;
        ///     delegate* // keep
        ///             managed<int, void> guarded;
        /// // After:
        ///     delegate* managed<int, void> joined;
        ///     delegate* // keep
        ///         managed<int, void> guarded;
        /// // Before and after (unchanged):
        ///     delegate * <int, void> spaced;
        /// ]]></code></example>
        internal (FunctionPointerTypeSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint continuationIndentCount = indentationWalker.GetIndentCount(node) + 1;

            (FunctionPointerTypeSyntax result, bool changed) =
                node.ReformatHeaderBoundary(
                    node.DelegateKeyword,
                    node.AsteriskToken,
                    default,
                    continuationIndentCount,
                    options,
                    newLine,
                    cancellationToken
                );

            if (result.CallingConvention is { } convention)
            {
                (result, bool conventionChanged) =
                    result.ReformatHeaderBoundary(
                        result.AsteriskToken,
                        convention,
                        SyntaxFactory.TriviaList(SyntaxFactory.Space),
                        continuationIndentCount,
                        options,
                        newLine,
                        cancellationToken
                    );

                changed |= conventionChanged;
            }

            (result, bool listChanged) =
                result.ReformatHeaderBoundary(
                    result.GetTokenBeforeParameterList(),
                    result.ParameterList,
                    default,
                    continuationIndentCount,
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, changed || listChanged);
        }

        /// <summary>
        /// Predicts whether this type will be multiline after formatting: a protected owned break remains, or the
        /// calling convention or signature list will be multiline. Read-only.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// delegate
        ///     *<int, void>     // false: the break joins
        /// delegate* // keep
        ///     <int, void>      // true: the guarded break remains
        /// ]]></code></example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.HasProtectedBreak(node.DelegateKeyword, node.AsteriskToken, cancellationToken)
            || (
                node.CallingConvention is { } convention
                && (
                    node.HasProtectedBreak(node.AsteriskToken, convention, cancellationToken)
                    || convention.WillBeMultiline(options, indentationWalker, cancellationToken)
                )
            )
            || node.HasProtectedBreak(node.GetTokenBeforeParameterList(), node.ParameterList, cancellationToken)
            || node.ParameterList.WillBeMultiline(options, indentationWalker, cancellationToken);

        /// <summary>Returns the convention's last token when present, otherwise <c>*</c>.</summary>
        /// <example>For <c>delegate* unmanaged[Cdecl]&lt;int&gt;</c> returns <c>]</c>; for
        /// <c>delegate*&lt;int&gt;</c> returns <c>*</c>.</example>
        private SyntaxToken GetTokenBeforeParameterList() =>
            node.CallingConvention?.GetLastToken() ?? node.AsteriskToken;

        /// <summary>Whether a break before the following part remains because protective trivia keeps it.</summary>
        /// <example><c>delegate⏎*</c> returns false (it joins); <c>delegate // keep⏎*</c> returns true.</example>
        private bool HasProtectedBreak(
            SyntaxToken previous,
            SyntaxNodeOrToken following,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken first =
                following.IsNode
                    ? following.AsNode()!.GetFirstToken()
                    : following.AsToken();

            return !previous.Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, cancellationToken)
                && !previous.JoinWhitespaceOnlyBoundary(following, default, cancellationToken).Changed;
        }
    }

    extension(FunctionPointerTypeSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this function pointer type's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// delegate *  managed <int, void>
        /// // After:
        /// delegate* managed<int, void>
        /// ]]></code></example>
        internal (FunctionPointerTypeSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this function pointer type's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.DelegateKeyword) => InlineSeparator.None,
                _ when left.Is(node.CallingConvention) => InlineSeparator.None,
                _ when right.Is(node.CallingConvention) => InlineSeparator.Space,
                _ when right.Is(node.ParameterList) => InlineSeparator.None,
                _ => null
            };
    }
}
