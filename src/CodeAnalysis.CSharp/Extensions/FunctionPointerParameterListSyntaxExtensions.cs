using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class FunctionPointerParameterListSyntaxExtensions
{
    extension(FunctionPointerParameterListSyntax node)
    {
        /// <summary>
        /// Formats a function-pointer signature list at baseline B, the level of the code leading the <c>&lt;</c>
        /// line: entries, commas and interior comments use B + 1, <c>&gt;</c> uses B. An authored multiline list
        /// chops, joining whitespace-only comma breaks and removing gaps. A compact list chops only when its line,
        /// measured in the available parent context, exceeds the maximum length. The function pointer places
        /// <c>&lt;</c>; entry interiors stay with their owners.
        /// </summary>
        /// <example>At field level 1 and max_line_length = 46:
        /// <code><![CDATA[
        /// // Before:
        ///     delegate*<int
        ///
        ///         , long> first;
        ///     delegate*<int, long, string, decimal, void>
        ///         second;
        /// // After:
        ///     delegate*<
        ///         int,
        ///         long
        ///     > first;
        ///     delegate*<
        ///         int,
        ///         long,
        ///         string,
        ///         decimal,
        ///         void
        ///     >
        ///         second;
        /// ]]></code></example>
        internal (FunctionPointerParameterListSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(indentationWalker.GetInContext(node).GreaterThanToken);
            bool expanded = node.IsAuthoredMultiline(options, indentationWalker, cancellationToken);

            (FunctionPointerParameterListSyntax result, bool changed) =
                node.Reformat(options, indentCount, expanded, newLine, cancellationToken);

            if (expanded || !node.ExceedsWidthBeforeFollowingReduction(result, options, indentationWalker, cancellationToken))
            {
                return (result, changed);
            }

            (result, bool chopped) =
                result.Reformat(options, indentCount, true, newLine, cancellationToken);

            return (result, changed || chopped);
        }

        /// <summary>
        /// Predicts whether this list will be multiline after its own formatting at its current position: it is
        /// authored multiline, or its line is too long. Read-only.
        /// </summary>
        /// <example>At default width:
        /// <code><![CDATA[
        /// <int, void>          // false
        /// <int,
        ///     void>            // true
        /// ]]></code></example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsAuthoredMultiline(options, indentationWalker, cancellationToken)
            || node.ExceedsWidthBeforeFollowingReduction(node, options, indentationWalker, cancellationToken);

        /// <summary>
        /// Tests whether the candidate's line exceeds the maximum width in the list's parent context while the
        /// reduction right of its function-pointer type, the following parameter chop or value split, does not make
        /// it fit. Read-only.
        /// </summary>
        /// <example>At max_line_length = 40 and declaration level 1:
        /// <code><![CDATA[
        /// delegate*<int, void> O(int value, string t) => null;   // false: the parameters chop first
        /// delegate*<int, long, string, decimal, void> second;    // true: no reduction to the right
        /// ]]></code></example>
        private bool ExceedsWidthBeforeFollowingReduction(
            FunctionPointerParameterListSyntax candidate,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            if (!indentationWalker.IsMaxLineLengthExceeded(node, candidate, options))
            {
                return false;
            }

            FunctionPointerParameterListSyntax contextual =
                (FunctionPointerParameterListSyntax)indentationWalker.GetInContext(node, candidate);

            return contextual.Parent is not { } type
                || !type.FitsAfterFollowingReduction(contextual.LessThanToken, options, cancellationToken);
        }

        /// <summary>
        /// Whether this list is authored multiline: a break remains at an owned boundary or inside an entry that
        /// will be multiline. A break inside an entry that the entry's owner will join does not count.
        /// </summary>
        /// <example>See <see cref="MultilinePredictionExtensions"/> for the shared rule.</example>
        private bool IsAuthoredMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsAuthoredMultiline(
                node.LessThanToken,
                node.Parameters.GetWithSeparators(),
                node.GreaterThanToken,
                options,
                indentationWalker,
                cancellationToken
            );

        /// <summary>
        /// Joins whitespace-only comma breaks, then normalizes entry, comma and closer boundaries at the supplied
        /// baseline, chopped when <paramref name="expanded"/>. Entry interiors and the opener are unchanged.
        /// </summary>
        /// <example>At baseline 1 with expanded = true:
        /// <code><![CDATA[
        /// // Before:
        ///     delegate*<int
        ///     , void>
        /// // After:
        ///     delegate*<
        ///         int,
        ///         void
        ///     >
        /// ]]></code></example>
        private (FunctionPointerParameterListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint indentCount,
            bool expanded,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (FunctionPointerParameterListSyntax result, bool joined) = node.JoinCommas(cancellationToken);

            (result, bool normalized) =
                result.ReformatSeparatedListBoundaries(
                    result.LessThanToken,
                    result.Parameters.GetWithSeparators(),
                    result.GreaterThanToken,
                    options,
                    indentCount,
                    expanded,
                    newLine,
                    cancellationToken
                );

            return (result, joined || normalized);
        }

        /// <summary>
        /// Joins whitespace-only breaks before commas without a separator; comment-guarded commas stay.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// // Before:
        /// delegate*<int
        ///     , void>
        /// // After this operation only:
        /// delegate*<int, void>
        /// ]]></code></example>
        private (FunctionPointerParameterListSyntax Node, bool Changed) JoinCommas(CancellationToken cancellationToken)
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            for (int index = 0; index < node.Parameters.SeparatorCount; index++)
            {
                SyntaxToken previous = node.Parameters[index].GetLastToken();
                SyntaxToken comma = node.Parameters.GetSeparator(index);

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

    extension(FunctionPointerParameterListSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this function pointer parameter list's own parts to the separators of Roslyn's
        /// default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// < int ,  void >
        /// // After:
        /// <int, void>
        /// ]]></code></example>
        internal (FunctionPointerParameterListSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this function pointer parameter list's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.LessThanToken) => InlineSeparator.None,
                _ when left.IsIn(node.Parameters) => InlineSeparator.None,
                _ when left.IsSeparatorOf(node.Parameters) => InlineSeparator.Space,
                _ => null
            };
    }
}
