using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ParenthesizedVariableDesignationSyntaxExtensions
{
    private const uint CompactTextLimit = 50;

    extension(ParenthesizedVariableDesignationSyntax node)
    {
        /// <summary>
        /// Formats the parentheses, designation starts and commas of a deconstruction designation at its baseline
        /// B: designations and interior comments use B + 1, <c>)</c> uses B. A multiline designation chops, joining
        /// whitespace-only comma breaks and removing gaps. A compact designation expands when
        /// <see cref="WillExpand"/> selects it. The containing declaration or pattern places <c>(</c>; a nested
        /// designation formats its own interior.
        /// </summary>
        /// <example>At baseline 2 with four-space indentation:
        /// <code>
        /// // Before:
        ///         var (first
        ///
        ///             , second, _)
        /// // After:
        ///         var (
        ///             first,
        ///             second,
        ///             _
        ///         )
        /// // Before and after (unchanged):
        ///         var (key, (code, name))
        /// </code></example>
        internal (ParenthesizedVariableDesignationSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            bool expanded =
                node.IsMultiline(cancellationToken)
                || node.WillExpand(options, cancellationToken);

            (ParenthesizedVariableDesignationSyntax result, bool joined) = node.JoinCommas(cancellationToken);

            (result, bool normalized) =
                result.ReformatSeparatedListBoundaries(
                    result.OpenParenToken,
                    result.Variables.GetWithSeparators(),
                    result.CloseParenToken,
                    options,
                    indentCount,
                    expanded,
                    newLine,
                    cancellationToken
                );

            return (result, joined || normalized);
        }

        /// <summary>
        /// Predicts whether this designation will be multiline after its own formatting at its current position:
        /// it already spans lines, or <see cref="WillExpand"/> expands it. Read-only.
        /// </summary>
        /// <example>
        /// <c>(firstValue, secondValue, thirdValueWithLongerName)</c> returns true (51 characters);
        /// <c>(a, b, c, d, _)</c> returns false.
        /// </example>
        internal bool WillBeMultiline(FormattingOptions options, CancellationToken cancellationToken) =>
            node.HasMultilineSpan(cancellationToken)
            || node.WillExpand(options, cancellationToken);

        /// <summary>
        /// Decides expansion of a compact designation: the local <c>(…)</c> is longer than 50 characters. Neither
        /// designation count nor line width alone expands it. A nested designation cannot expand while this one
        /// stays compact: it is shorter and multiline only if this one is.
        /// </summary>
        /// <example>
        /// <code>
        /// (firstValue, secondValue, thirdValueWithLongNames)    // false: exactly 50 characters
        /// (firstValue, secondValue, thirdValueWithLongerName)   // true: 51 characters
        /// (a, b, c, d, _)                                       // false: count alone never expands
        /// </code></example>
        private bool WillExpand(FormattingOptions options, CancellationToken cancellationToken) =>
            !node.IsMultiline(cancellationToken)
            && node.OpenParenToken.IsSyntaxWidthExceeded(
                node.CloseParenToken,
                CompactTextLimit,
                options.IndentSize,
                cancellationToken
            );

        /// <summary>
        /// Joins whitespace-only breaks before commas without a separator; comment-guarded commas stay.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// (
        ///     first
        ///     , second
        /// )
        /// // After this operation only:
        /// (
        ///     first, second
        /// )
        /// </code></example>
        private (ParenthesizedVariableDesignationSyntax Node, bool Changed) JoinCommas(
            CancellationToken cancellationToken
        )
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            for (int index = 0; index < node.Variables.SeparatorCount; index++)
            {
                SyntaxToken previous = node.Variables[index].GetLastToken();
                SyntaxToken comma = node.Variables.GetSeparator(index);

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

        private bool IsMultiline(CancellationToken cancellationToken) =>
            !node.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                node.CloseParenToken.Span,
                node.SyntaxTree,
                cancellationToken
            );
    }

    extension(ParenthesizedVariableDesignationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this parenthesized variable designation's own parts to the separators of
        /// Roslyn's default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own
        /// owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// ( k ,  v )
        /// // After:
        /// (k, v)
        /// ]]></code></example>
        internal (ParenthesizedVariableDesignationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this parenthesized variable designation's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ when left.IsIn(node.Variables) => InlineSeparator.None,
                _ when left.IsSeparatorOf(node.Variables) => InlineSeparator.Space,
                _ => null
            };
    }
}
