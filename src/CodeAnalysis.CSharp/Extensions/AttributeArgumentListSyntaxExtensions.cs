using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class AttributeArgumentListSyntaxExtensions
{
    extension(AttributeArgumentListSyntax node)
    {
        /// <summary>
        /// Applies the argument-list profile to an attribute's argument list: joins whitespace-only entry / comma
        /// breaks, normalizes owned boundaries at the list baseline, and chops a nonempty list for authored multiline
        /// shape, a multiline argument, or an overlong line. The attribute list places the attribute; argument
        /// interiors stay with their owners.
        /// </summary>
        /// <example>At list baseline 2 with default options:
        /// <code>
        /// // Before:
        ///         System.Obsolete("x",
        ///             true)
        /// // After (Changed = true):
        ///         System.Obsolete(
        ///             "x",
        ///             true
        ///         )
        /// // Before and after (unchanged):
        ///         System.Obsolete("x", true)
        /// </code></example>
        internal (AttributeArgumentListSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            bool authoredMultiline =
                node.IsAuthoredMultiline(
                    node.OpenParenToken,
                    node.Arguments.GetWithSeparators(),
                    node.CloseParenToken,
                    options,
                    indentationWalker,
                    cancellationToken
                );

            (AttributeArgumentListSyntax result, bool normalized) =
                node.Reformat(options, indentCount, authoredMultiline, newLine, cancellationToken);

            bool widthChanged = false;

            if (!authoredMultiline
                && node.WillChop(result, options, indentationWalker, cancellationToken)
            )
            {
                (result, widthChanged) =
                    result.Reformat(options, indentCount, true, newLine, cancellationToken);
            }

            return (result, normalized || widthChanged);
        }

        /// <summary>
        /// Predicts whether this list will be multiline after formatting: it is authored multiline, an argument will be
        /// multiline, or its line will exceed the maximum width. Read-only.
        /// </summary>
        /// <example><c>("x", true)</c> within the limit: false. <c>("x",</c> / <c>true)</c>: true.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsAuthoredMultiline(
                node.OpenParenToken,
                node.Arguments.GetWithSeparators(),
                node.CloseParenToken,
                options,
                indentationWalker,
                cancellationToken
            )
            || node.WillChop(node, options, indentationWalker, cancellationToken);

        /// <summary>
        /// Decides the chop for a still-compact candidate: a nonempty list chops when an argument will be multiline or
        /// the candidate's line exceeds the maximum width.
        /// </summary>
        /// <example>With a maximum line length of 40: <c>System.Obsolete("abcdefg", true)</c> at column 8 fits
        /// (false); <c>System.Obsolete("abcdefgh", true)</c> exceeds it (true).</example>
        private bool WillChop(
            AttributeArgumentListSyntax candidate,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            candidate.Arguments.Count > 0
            && (
                node.Arguments.Any(argument => argument.WillBeMultiline(options, indentationWalker, cancellationToken))
                || indentationWalker.IsMaxLineLengthExceeded(node, candidate, options)
                // A compact list that spans lines has only breaks its entries will join, so its line measures as joined.
                || (
                    candidate.HasMultilineSpan(cancellationToken)
                    && indentationWalker.IsJoinedMaxLineLengthExceeded(
                        node,
                        candidate,
                        candidate.OpenParenToken,
                        candidate.CloseParenToken,
                        options
                    )
                )
            );

        /// <summary>
        /// Joins whitespace-only entry / comma breaks and normalizes owned boundaries, chopped when <paramref
        /// name="expanded"/>.
        /// </summary>
        /// <example>With <paramref name="expanded"/> = true at baseline 2:
        /// <code>
        /// // Before:
        ///         ("x"
        ///             , true)
        /// // After:
        ///         (
        ///             "x",
        ///             true
        ///         )
        /// </code></example>
        private (AttributeArgumentListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint indentCount,
            bool expanded,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (AttributeArgumentListSyntax result, bool joined) = node.JoinOwnedBoundaries(cancellationToken);

            (result, bool normalized) =
                result.ReformatSeparatedListBoundaries(
                    result.OpenParenToken,
                    result.Arguments.GetWithSeparators(),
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
        /// Joins each whitespace-only break between an argument and its following comma with no separator.
        /// </summary>
        /// <example><c>"x"</c> / <c>, true</c> becomes <c>"x", true</c>; <c>"x" // c</c> / <c>, true</c> stays.
        /// </example>
        private (AttributeArgumentListSyntax Node, bool Changed) JoinOwnedBoundaries(
            CancellationToken cancellationToken
        )
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            for (int index = 0; index < node.Arguments.SeparatorCount; index++)
            {
                SyntaxToken previous = node.Arguments[index].GetLastToken();
                SyntaxToken separator = node.Arguments.GetSeparator(index);

                (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                    previous.JoinWhitespaceOnlyBoundary(separator, default, cancellationToken);

                if (changed)
                {
                    replacements[previous] = previous.WithTrailingTrivia(trailing);
                    replacements[separator] = separator.WithLeadingTrivia(leading);
                }
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
        }
    }

    extension(AttributeArgumentListSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this attribute argument list's own parts to the separators of Roslyn's default
        /// C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// ( "x" ,true )
        /// // After:
        /// ("x", true)
        /// ]]></code></example>
        internal (AttributeArgumentListSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this attribute argument list's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ when left.IsIn(node.Arguments) => InlineSeparator.None,
                _ when left.IsSeparatorOf(node.Arguments) => InlineSeparator.Space,
                _ => null
            };
    }
}
