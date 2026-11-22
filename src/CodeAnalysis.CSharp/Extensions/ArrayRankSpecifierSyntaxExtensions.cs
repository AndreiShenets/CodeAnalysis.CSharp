using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ArrayRankSpecifierSyntaxExtensions
{
    extension(ArrayRankSpecifierSyntax node)
    {
        /// <summary>
        /// Formats one rank at its baseline B. Omitted sizes (<c>[,]</c>) treat each <c>[</c>, comma and <c>]</c>
        /// boundary independently: a whitespace-only break joins with no separator and inline spacing stays; a
        /// protected comma stays at B + 1 and a protected <c>]</c> at B, with gaps removed and standalone comments
        /// at B + 1. Sized ranks follow the argument-list profile: whitespace-only size / comma breaks join, and the
        /// sizes are chopped one per line at B + 1 with <c>]</c> at B when the rank is already multiline, a size
        /// will be multiline, or the line is too long. Rank placement belongs to the array type; size interiors
        /// keep their owners.
        /// </summary>
        /// <example>At baseline 2 and max_line_length = 50:
        /// <code>
        /// // Before:
        ///         int[
        ///             ,
        ///         ]
        ///         int[, // keep
        ///         ,]
        ///         new int[2,
        ///             3]
        ///         new byte[headerLength + payloadLength]
        /// // After:
        ///         int[,]
        ///         int[, // keep
        ///             ,]
        ///         new int[
        ///             2,
        ///             3
        ///         ]
        ///         new byte[
        ///             headerLength + payloadLength
        ///         ]
        /// </code></example>
        internal (ArrayRankSpecifierSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            if (node.IsOmittedOnly())
            {
                return node.ReformatOmitted(indentCount, options, newLine, cancellationToken);
            }

            bool authoredMultiline =
                node.IsAuthoredMultiline(
                    node.OpenBracketToken,
                    node.Sizes.GetWithSeparators(),
                    node.CloseBracketToken,
                    options,
                    indentationWalker,
                    cancellationToken
                );

            (ArrayRankSpecifierSyntax result, bool normalized) =
                node.ReformatSized(options, indentCount, authoredMultiline, newLine, cancellationToken);

            bool widthChanged = false;

            if (!authoredMultiline
                && node.WillChop(result, options, indentationWalker, cancellationToken)
            )
            {
                (result, widthChanged) =
                    result.ReformatSized(options, indentCount, true, newLine, cancellationToken);
            }

            return (result, normalized || widthChanged);
        }

        /// <summary>
        /// Predicts whether this rank will be multiline after its own formatting at its current position. An
        /// omitted-size rank stays multiline only while a protected boundary remains; a sized rank already spanning
        /// lines stays multiline, and a compact one chops for a multiline size or an overlong line. Read-only.
        /// </summary>
        /// <example>At default width:
        /// <code>
        /// [
        /// ]              // false: the break joins
        /// [ // keep
        /// ]              // true
        /// [2, 3]         // false
        /// </code></example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            if (node.IsOmittedOnly())
            {
                List<SyntaxToken> tokens = node.GetOmittedTokens();

                for (int index = 1; index < tokens.Count; index++)
                {
                    SyntaxToken previous = tokens[index - 1];
                    SyntaxToken following = tokens[index];

                    if (!previous.Span.ConnectsOnTheSameLineWith(following.Span, node.SyntaxTree, cancellationToken)
                        && !previous.JoinWhitespaceOnlyBoundary(following, default, cancellationToken).Changed
                    )
                    {
                        return true;
                    }
                }

                return false;
            }

            return node.IsAuthoredMultiline(
                    node.OpenBracketToken,
                    node.Sizes.GetWithSeparators(),
                    node.CloseBracketToken,
                    options,
                    indentationWalker,
                    cancellationToken
                )
                || node.WillChop(node, options, indentationWalker, cancellationToken);
        }

        /// <summary>
        /// Decides chopping of a compact sized rank: a size will be multiline, or the candidate's line, measured in
        /// the rank's available parent context, exceeds the maximum length. Equality fits.
        /// </summary>
        /// <example>At max_line_length = 50 and statement level 3:
        /// <code>
        /// new byte[headerLength + payloadLength]   // true: 51 characters
        /// new int[2, 3]                            // false
        /// </code></example>
        private bool WillChop(
            ArrayRankSpecifierSyntax candidate,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.Sizes.Any(size => size.WillBeMultiline(options, indentationWalker, cancellationToken))
            || indentationWalker.IsMaxLineLengthExceeded(node, candidate, options);

        /// <summary>
        /// Joins whitespace-only size / comma breaks, then normalizes size, comma and closer boundaries at the
        /// supplied rank baseline, with optional chopping. The authored multiline shape is captured before joining.
        /// </summary>
        /// <example>At rank level 2:
        /// <code>
        /// // Before:
        ///         new int[
        ///             2
        ///             , 3]
        /// // After:
        ///         new int[
        ///             2,
        ///             3
        ///         ]
        /// </code></example>
        private (ArrayRankSpecifierSyntax Node, bool Changed) ReformatSized(
            FormattingOptions options,
            uint indentCount,
            bool expanded,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (ArrayRankSpecifierSyntax result, bool joined) = node.JoinCommaBoundaries(cancellationToken);

            (result, bool normalized) =
                result.ReformatSeparatedListBoundaries(
                    result.OpenBracketToken,
                    result.Sizes.GetWithSeparators(),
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
        /// Joins whitespace-only size / comma boundaries without a separator. Protective trivia keeps a comma
        /// separate; size interiors are untouched.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// new int[2
        ///     , 3]
        /// // After this operation only:
        /// new int[2, 3]
        /// </code></example>
        private (ArrayRankSpecifierSyntax Node, bool Changed) JoinCommaBoundaries(CancellationToken cancellationToken)
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            for (int index = 0; index < node.Sizes.SeparatorCount; index++)
            {
                SyntaxToken previous = node.Sizes[index].GetLastToken();
                SyntaxToken comma = node.Sizes.GetSeparator(index);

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

        /// <summary>
        /// Formats an omitted-size rank one boundary at a time, in <c>[</c>, commas, <c>]</c> order. A
        /// whitespace-only break joins with no separator; a protected comma stays at B + 1 and a protected
        /// <c>]</c> at B, with gaps removed and standalone comments at B + 1.
        /// </summary>
        /// <example>At rank level 1:
        /// <code>
        /// // Before:
        ///     int[, // keep
        ///
        ///     ,
        ///         ]
        /// // After:
        ///     int[, // keep
        ///         ,]
        /// </code></example>
        private (ArrayRankSpecifierSyntax Node, bool Changed) ReformatOmitted(
            uint indentCount,
            FormattingOptions options,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            ArrayRankSpecifierSyntax result = node;
            bool changed = false;
            int count = node.GetOmittedTokens().Count;

            for (int index = 1; index < count; index++)
            {
                List<SyntaxToken> tokens = result.GetOmittedTokens();
                bool closer = index == count - 1;

                (result, bool tokenChanged) =
                    result.ReformatHeaderBoundary(
                        tokens[index - 1],
                        tokens[index],
                        default,
                        closer ? indentCount : indentCount + 1,
                        options,
                        newLine,
                        cancellationToken,
                        commentIndentCount: indentCount + 1
                    );

                changed |= tokenChanged;
            }

            return (result, changed);
        }

        /// <summary>Returns <c>[</c>, the commas and <c>]</c> of an omitted-size rank, in order.</summary>
        /// <example>For <c>[,]</c>: <c>[</c>, <c>,</c>, <c>]</c>.</example>
        private List<SyntaxToken> GetOmittedTokens() =>
            [node.OpenBracketToken, .. node.Sizes.GetSeparators(), node.CloseBracketToken];

        private bool IsOmittedOnly() =>
            node.Sizes.All(static size => size is OmittedArraySizeExpressionSyntax);
    }

    extension(ArrayRankSpecifierSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this array rank specifier's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [ 2 ,  3 ]
        /// // After:
        /// [2, 3]
        /// ]]></code></example>
        internal (ArrayRankSpecifierSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this array rank specifier's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.IsSeparatorOf(node.Sizes) && right.IsIn(node.Sizes) => InlineSeparator.Space,
                _ when left.Is(node.OpenBracketToken) => InlineSeparator.None,
                _ when left.IsIn(node.Sizes) => InlineSeparator.None,
                _ when right.Is(node.CloseBracketToken) => InlineSeparator.None,
                _ when right.IsSeparatorOf(node.Sizes) => InlineSeparator.None,
                _ => null
            };
    }
}
