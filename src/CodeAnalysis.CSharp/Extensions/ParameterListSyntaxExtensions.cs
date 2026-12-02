using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ParameterListSyntaxExtensions
{
    extension(ParameterListSyntax node)
    {
        /// <summary>
        /// Joins owned whitespace-only boundaries and normalizes parameters and the closer at the supplied baseline.
        /// Chops a nonempty list when authored multiline or when its current source line exceeds the width limit.
        /// </summary>
        /// <remarks>
        /// Preserves opener placement, parameter interiors, exterior trivia, and already-inline spacing.
        /// Comments and directives protect comma separation and empty-list interiors from joining.
        /// </remarks>
        /// <example>
        /// Four-space indentation, <c>indentCount = 1</c>, and <c>max_line_length = 35</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M(int first, int second) { }
        /// }
        /// // After replacing the list (Changed = true; body placement belongs to the method):
        /// class C
        /// {
        ///     void M(
        ///         int first,
        ///         int second
        ///     ) { }
        /// }
        /// </code>
        /// </example>
        internal (ParameterListSyntax Node, bool Changed) Reformat(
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
                    node.Parameters.GetWithSeparators(),
                    node.CloseParenToken,
                    options,
                    indentationWalker,
                    cancellationToken
                );

            (ParameterListSyntax result, bool normalized) =
                node.Reformat(options, indentCount, authoredMultiline, newLine, cancellationToken);

            bool widthChanged = false;

            // A compact list that spans lines has only breaks its parameters will join, so it measures as joined.
            if (result.Parameters.Count > 0
                && !authoredMultiline
                && (
                    indentationWalker.IsMaxLineLengthExceeded(node, result, options)
                    || (
                        result.HasMultilineSpan(cancellationToken)
                        && indentationWalker.IsJoinedMaxLineLengthExceeded(
                            node,
                            result,
                            result.OpenParenToken,
                            result.CloseParenToken,
                            options
                        )
                    )
                )
            )
            {
                (result, widthChanged) =
                    result.Reformat(options, indentCount, true, newLine, cancellationToken);
            }

            return (result, normalized || widthChanged);
        }

        /// <summary>
        /// Predicts whether this list will be multiline after its own formatting at its current position, by the
        /// rules <see cref="Reformat(ParameterListSyntax, FormattingOptions, StructuralHonestyIndentationWalker, SyntaxTrivia, CancellationToken)"/>
        /// applies: an empty list after its empty-interior join; otherwise authored multiline, or a line past max
        /// width. Read-only; call on the original list.
        /// </summary>
        /// <example>
        /// <code>
        /// void M(
        ///     ) { }                 // false: the whitespace-only empty interior joins
        /// void M(int
        ///     [] values) { }        // false: the parameter's type break joins
        /// void M(
        ///     int value) { }        // true: the opener break remains
        /// </code></example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.Parameters.Count == 0
                ? !node.IsSingleLineAfterEmptyJoin(cancellationToken)
                : node.IsAuthoredMultiline(
                    node.OpenParenToken,
                    node.Parameters.GetWithSeparators(),
                    node.CloseParenToken,
                    options,
                    indentationWalker,
                    cancellationToken
                )
                || indentationWalker.IsMaxLineLengthExceeded(node, node, options)
                || (
                    node.HasMultilineSpan(cancellationToken)
                    && indentationWalker.IsJoinedMaxLineLengthExceeded(
                        node,
                        node,
                        node.OpenParenToken,
                        node.CloseParenToken,
                        options
                    )
                );

        /// <summary>
        /// Applies owned joins and normalization in the caller-selected shape: chopped when
        /// <paramref name="expanded"/> (authored multiline or width), otherwise compact boundaries are kept.
        /// An empty list instead follows its own empty-interior join.
        /// </summary>
        /// <example>With default options and baseline 0:
        /// <code>
        /// // Before (expanded = true):
        /// delegate void D(int first,
        /// int second);
        /// // After:
        /// delegate void D(
        ///     int first,
        ///     int second
        /// );
        /// // Before and after (expanded = false, unchanged):
        /// delegate void E(int first, int second);
        /// </code></example>
        internal (ParameterListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint indentCount,
            bool expanded,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (ParameterListSyntax result, bool joined) = node.JoinOwnedBoundaries(cancellationToken);

            if (result.Parameters.Count == 0)
            {
                expanded = result.IsMultiline(cancellationToken);
            }

            (result, bool normalized) =
                result.ReformatSeparatedListBoundaries(
                    result.OpenParenToken,
                    result.Parameters.GetWithSeparators(),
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
        /// Reports whether this list is single-line, or becomes single-line through its own whitespace-only
        /// empty-interior join. Lets a host classify its header as the list will be after the list's own formatting,
        /// without applying or requesting that formatting.
        /// </summary>
        /// <example><code>
        /// // true: single-line
        /// ~C() { }
        /// // true: whitespace-only empty interior joins
        /// ~C(
        ///
        ///     ) { }
        /// // false: the comment protects the interior
        /// ~C(
        ///     /* reserved */
        ///     ) { }
        /// </code></example>
        internal bool IsSingleLineAfterEmptyJoin(CancellationToken cancellationToken) =>
            node.Span.IsSingleLine(node.SyntaxTree, cancellationToken)
            || (
                node.Parameters.Count == 0
                && node.OpenParenToken.TrailingTrivia.Concat(node.CloseParenToken.LeadingTrivia)
                    .All(
                        static trivia =>
                            trivia.Kind()
                                is SyntaxKind.WhitespaceTrivia
                                or SyntaxKind.EndOfLineTrivia
                    )
            );

        /// <summary>
        /// Predicts whether this inline nonempty list's independent chopping leaves a fitting header.
        /// Measures the current line's prefix through '(' with structural indentation, using the supplied
        /// context and any token on that line. The line must start within that context's FullSpan.
        /// Empty, multiline or detached lists and protected opener trivia cannot supply this reduction, except that a
        /// list that <paramref name="willChop"/> (it is or will be multiline) chops regardless of its current span.
        /// No parameter layout is generated, applied or requested.
        /// </summary>
        /// <example>At baseline 0 with max_line_length = 30:
        /// <code><![CDATA[
        /// // Input: delegate void D<T>(T first, T second);
        /// // Result: true; "delegate void D<T>(" fits.
        /// // Input: delegate System.Action LongDelegate<T>(T value);
        /// // Result: false; the retained prefix still exceeds 30.
        /// ]]></code></example>
        internal bool FitsAfterParameterChopping(
            SyntaxNode context,
            SyntaxToken tokenOnLine,
            FormattingOptions options,
            uint indentCount,
            CancellationToken cancellationToken,
            bool willChop = false
        )
        {
            if (node.Parameters.Count == 0
                || (!willChop && !node.Span.IsSingleLine(node.SyntaxTree, cancellationToken))
                || !tokenOnLine.Span.ConnectsOnTheSameLineWith(
                    node.OpenParenToken.Span,
                    node.SyntaxTree,
                    cancellationToken
                )
                || node.OpenParenToken.TrailingTrivia.Any(static trivia =>
                    !trivia.IsKind(SyntaxKind.WhitespaceTrivia) && !trivia.IsKind(SyntaxKind.EndOfLineTrivia)
                )
            )
            {
                return false;
            }

            return !context.IsMaxLineLengthExceeded(
                options,
                tokenOnLine,
                indentCount,
                node.OpenParenToken,
                cancellationToken
            );
        }

        /// <summary>
        /// Selects parameter/comma boundaries and empty interiors for whitespace-only joining.
        /// Only boundary trivia changes; comment/directive guards, parameter interiors and exterior placement survive.
        /// </summary>
        /// <example>With any indentation options:
        /// <code>
        /// // Before:
        /// delegate void D(
        ///     int first
        ///     , int second
        /// );
        /// // After this operation only:
        /// delegate void D(
        ///     int first, int second
        /// );
        /// // Before:
        /// delegate void E(
        /// );
        /// // After:
        /// delegate void E();
        /// // Before and after (unchanged: the comment protects separation):
        /// delegate void F(
        /// /* reserved */
        /// );
        /// </code></example>
        private (ParameterListSyntax Node, bool Changed) JoinOwnedBoundaries(CancellationToken cancellationToken)
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            if (node.Parameters.Count == 0)
            {
                Join(node.OpenParenToken, node.CloseParenToken);
            }
            else
            {
                for (int index = 0; index < node.Parameters.SeparatorCount; index++)
                {
                    Join(node.Parameters[index].GetLastToken(), node.Parameters.GetSeparator(index));
                }
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);

            void Join(SyntaxToken previous, SyntaxToken following)
            {
                (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                    previous.JoinWhitespaceOnlyBoundary(following, default, cancellationToken);

                if (changed)
                {
                    replacements[previous] = previous.WithTrailingTrivia(trailing);
                    replacements[following] = following.WithLeadingTrivia(leading);
                }
            }
        }

        private bool IsMultiline(CancellationToken cancellationToken) =>
            !node.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                node.CloseParenToken.Span,
                node.SyntaxTree,
                cancellationToken
            );
    }

    extension(TextSpan span)
    {
        /// <summary>
        /// Classifies a host span as it will be after the contained list's own whitespace-only empty-interior join.
        /// Lets a host classify header shape before that join without applying or requesting it. A missing list,
        /// a list outside the span, or a protected or nonempty multiline list leaves ordinary physical classification.
        /// </summary>
        /// <example><code>
        /// // Span from void through the body; list M's empty parentheses:
        /// // false: the empty interior joins, leaving "void M() { }"
        /// void M(
        /// ) { }
        /// // true: the body starts on another line
        /// void M(
        /// )
        /// { }
        /// // true: the comment protects the interior
        /// void M(
        ///     /* reserved */
        /// ) { }
        /// </code></example>
        internal bool IsMultilineAfterEmptyJoin(
            ParameterListSyntax? list,
            SyntaxTree syntaxTree,
            CancellationToken cancellationToken
        ) =>
            list is null
            || !span.Contains(list.Span)
            || !list.IsSingleLineAfterEmptyJoin(cancellationToken)
                ? span.IsMultiline(syntaxTree, cancellationToken)
                : TextSpan.FromBounds(span.Start, list.SpanStart).IsMultiline(syntaxTree, cancellationToken)
                    || TextSpan.FromBounds(list.Span.End, span.End).IsMultiline(syntaxTree, cancellationToken);
    }

    extension(ParameterListSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this parameter list's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// ( x ,  y )
        /// // After:
        /// (x, y)
        /// ]]></code></example>
        internal (ParameterListSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this parameter list's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ when left.IsIn(node.Parameters) => InlineSeparator.None,
                _ when left.IsSeparatorOf(node.Parameters) => InlineSeparator.Space,
                _ => null
            };
    }
}
