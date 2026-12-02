using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class EqualsValueClauseSyntaxExtensions
{
    extension<THost>(THost host) where THost : SyntaxNode
    {
        /// <summary>
        /// Joins an equals that is alone on its line to the host token before it with one space, when that
        /// boundary is whitespace-only. The clause must belong to this host snapshot; the host owns the
        /// boundary before the clause. Protective trivia, or code after the equals on its line, leaves it unchanged.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// int Value
        ///     =
        ///         1;
        /// // After (Changed = true):
        /// int Value =
        ///         1;
        /// // Before and after (unchanged: the value follows the equals):
        /// int Value
        ///     = 1;
        /// </code></example>
        internal (THost Node, bool Changed) JoinLoneEquals(
            EqualsValueClauseSyntax clause,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken equalsToken = clause.EqualsToken;
            SyntaxToken preceding = equalsToken.GetPreviousToken();

            if (preceding.RawKind == 0
                || equalsToken.Span.ConnectsOnTheSameLineWith(
                    clause.Value.GetFirstToken().Span,
                    host.SyntaxTree,
                    cancellationToken
                )
            )
            {
                return (host, false);
            }

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                preceding.JoinWhitespaceOnlyBoundary(
                    equalsToken,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            return joined
                ? (
                    host.ReplaceTokens(
                        [preceding, equalsToken],
                        (original, _) =>
                            original == preceding
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    ),
                    true
                )
                : (host, false);
        }
    }

    extension(EqualsValueClauseSyntax clause)
    {
        /// <summary>
        /// Predicts whether this clause's independent split after a trailing equals leaves a fitting line.
        /// Measures the current line's prefix through '=' with structural indentation, using the supplied
        /// context and any token on that line. The line must start within that context's FullSpan.
        /// A leading equals, an already separated value or protected equals trivia cannot supply this reduction.
        /// No clause layout is generated, applied or requested.
        /// </summary>
        /// <example>At baseline 1 with max_line_length = 38:
        /// <code>
        /// // Input: public static int LongMemberName = 1;
        /// // Result: true; "    public static int LongMemberName =" fits.
        /// // Input: public static int LongerMemberName = 1;
        /// // Result: false; the retained prefix still exceeds 38.
        /// </code></example>
        internal bool FitsAfterValueSplit(
            SyntaxNode context,
            SyntaxToken tokenOnLine,
            FormattingOptions options,
            uint indentCount,
            CancellationToken cancellationToken
        ) =>
            clause.CanSplitAfterEquals(tokenOnLine, cancellationToken)
            && !context.IsMaxLineLengthExceeded(
                options,
                tokenOnLine,
                indentCount,
                clause.EqualsToken,
                cancellationToken,
                includeRetainedBoundaryTrivia: true
            );

        /// <summary>
        /// Predicts the same split as the structural-indentation overload, measuring the line's current
        /// indentation instead. Use it once the host has already placed that line.
        /// </summary>
        /// <example>With max_line_length = 30 and the declaration already placed at baseline 1:
        /// <code>
        /// // Input:     System.Int32 MemberName = 1;
        /// // Result: true; "    System.Int32 MemberName =" fits.
        /// </code></example>
        internal bool FitsAfterValueSplit(
            SyntaxNode context,
            SyntaxToken tokenOnLine,
            FormattingOptions options,
            CancellationToken cancellationToken
        ) =>
            clause.CanSplitAfterEquals(tokenOnLine, cancellationToken)
            && !context.IsMaxLineLengthExceeded(
                options,
                tokenOnLine,
                clause.EqualsToken,
                cancellationToken,
                includeRetainedBoundaryTrivia: true
            );

        /// <summary>
        /// Predicts the same split as the placed-line
        /// <see cref="FitsAfterValueSplit(SyntaxNode, SyntaxToken, FormattingOptions, CancellationToken)"/> when the
        /// breaks from <paramref name="lineStart"/> through '=' will join: the line from
        /// <paramref name="lineStart"/>'s line start through '=' is measured as joined.
        /// </summary>
        /// <example>At max_line_length = 28 and statement level 2:
        /// <code>
        /// // Input:
        /// //         (int First, System.
        /// //             Int32 Second) t = default;
        /// // Result: false; "        (int First, System.Int32 Second) t =" is 46 columns.
        /// </code></example>
        internal bool FitsAfterJoinedValueSplit(
            SyntaxToken lineStart,
            FormattingOptions options,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken equalsToken = clause.EqualsToken;

            return equalsToken.GetPreviousToken().Span.ConnectsOnTheSameLineWith(
                    equalsToken.Span,
                    clause.SyntaxTree,
                    cancellationToken
                )
                && equalsToken.Span.ConnectsOnTheSameLineWith(
                    clause.Value.GetFirstToken().Span,
                    clause.SyntaxTree,
                    cancellationToken
                )
                && !lineStart.IsJoinedPrefixMaxLineLengthExceeded(equalsToken, options, cancellationToken);
        }

        /// <summary>
        /// Tests whether this clause can supply a split after an inline trailing equals on the token's line.
        /// A leading equals or an already separated value cannot; a block comment after the equals stays with it.
        /// </summary>
        /// <example>
        /// <code>
        /// // Input: int Value = 1; Result: true.
        /// // Input: int Value = /* note */ 1; Result: true; the value moves below the comment.
        /// // Input: int Value =
        /// //            1;
        /// // Result: false; the value is already separated.
        /// </code></example>
        private bool CanSplitAfterEquals(SyntaxToken tokenOnLine, CancellationToken cancellationToken)
        {
            SyntaxToken equalsToken = clause.EqualsToken;

            return equalsToken.GetPreviousToken().Span.ConnectsOnTheSameLineWith(
                    equalsToken.Span,
                    clause.SyntaxTree,
                    cancellationToken
                )
                && equalsToken.Span.ConnectsOnTheSameLineWith(
                    clause.Value.GetFirstToken().Span,
                    clause.SyntaxTree,
                    cancellationToken
                )
                && tokenOnLine.Span.ConnectsOnTheSameLineWith(equalsToken.Span, clause.SyntaxTree, cancellationToken);
        }

        /// <summary>
        /// Formats only the equals/value boundary after the host establishes clause placement.
        /// A leading equals alone on its line joins the value with one space at a whitespace-only boundary.
        /// Normalizes a separated value start, then moves the value below a non-leading equals when
        /// the value is multiline or the full line exceeds the maximum width.
        /// Inline spacing, an authored leading equals with code after it, the value's interior, and both
        /// host-owned exterior boundaries remain unchanged.
        /// </summary>
        /// <example>With default indentation and max_line_length = 26:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     int LongMemberName = 1;
        /// }
        /// // After:
        /// class C
        /// {
        ///     int LongMemberName =
        ///         1;
        /// }
        /// // Before and after (unchanged: an authored leading equals keeps its inline value):
        /// class C
        /// {
        ///     string Text
        ///         = "A string longer than the configured limit";
        /// }
        /// // Before (a comment protects the host boundary, so the lone equals joins its value):
        /// class C
        /// {
        ///     int Value // keep
        ///         =
        ///             0;
        /// }
        /// // After:
        /// class C
        /// {
        ///     int Value // keep
        ///         = 0;
        /// }
        /// </code></example>
        internal (EqualsValueClauseSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool leadingEquals = indentationWalker.IsLeading(clause);
            uint continuationIndentCount = indentationWalker.GetIndentCount(clause) + (leadingEquals ? 0u : 1u);

            (EqualsValueClauseSyntax joinedClause, bool joined) =
                leadingEquals
                    ? clause.JoinLoneEqualsToValue(cancellationToken)
                    : (clause, false);

            (EqualsValueClauseSyntax result, bool changed) =
                joinedClause.Reformat(
                    options,
                    continuationIndentCount,
                    leadingEquals,
                    false,
                    newLine,
                    cancellationToken
                );

            changed |= joined;

            bool expanded = false;

            if (!leadingEquals
                && (
                    !result.EqualsToken.Span.ConnectsOnTheSameLineWith(
                        result.Value.GetFirstToken().Span,
                        result.SyntaxTree,
                        cancellationToken
                    )
                    || clause.Value.WillBeMultiline(options, indentationWalker, cancellationToken)
                    || indentationWalker.IsMaxLineLengthExceeded(clause, result, options)
                    // A value that will not be multiline joins its breaks, so its line measures as joined.
                    || (
                        result.Value.HasMultilineSpan(cancellationToken)
                        && indentationWalker.IsJoinedMaxLineLengthExceeded(
                            clause,
                            result,
                            result.EqualsToken,
                            result.Value.GetLastToken(),
                            options
                        )
                    )
                )
            )
            {
                (result, expanded) =
                    result.Reformat(options, continuationIndentCount, false, true, newLine, cancellationToken);
            }

            return (result, changed || expanded);
        }

        /// <summary>
        /// Predicts whether this clause will be multiline after its own formatting: a break remains between its own
        /// parts, its value will be multiline, or width moves an inline value below a trailing <c>=</c>, measured on
        /// the line as its value's joinable breaks will leave it. Read-only.
        /// </summary>
        /// <example>At max_line_length = 42 and statement level 3:
        /// <code>
        /// (System.IO.Stream s = System.IO.Stream.Null) s.Flush();   // true: the value moves below '='
        /// (System.IO.Stream s = null)                                // false
        /// </code></example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            clause.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || (
                !indentationWalker.IsLeading(clause)
                && (
                    indentationWalker.IsMaxLineLengthExceeded(clause, clause, options)
                    || (
                        clause.Value.HasMultilineSpan(cancellationToken)
                        && indentationWalker.IsJoinedMaxLineLengthExceeded(
                            clause,
                            clause,
                            clause.EqualsToken,
                            clause.Value.GetLastToken(),
                            options
                        )
                    )
                )
            );

        /// <summary>
        /// Joins a separated value to a leading equals with one space when their boundary is whitespace-only.
        /// The caller establishes that the equals leads its line; protective trivia keeps the value separated.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// int Value // keep
        ///     =
        ///
        ///         0;
        /// // After (Changed = true):
        /// int Value // keep
        ///     = 0;
        /// // Before and after (unchanged: a comment follows the equals):
        /// int Value // keep
        ///     = // reason
        ///         0;
        /// </code></example>
        private (EqualsValueClauseSyntax Node, bool Changed) JoinLoneEqualsToValue(CancellationToken cancellationToken)
        {
            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                clause.EqualsToken.JoinWhitespaceOnlyBoundary(
                    clause.Value,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            return joined
                ? (
                    clause.Update(
                        clause.EqualsToken.WithTrailingTrivia(trailing),
                        clause.Value.WithLeadingTrivia(leading)
                    ),
                    true
                )
                : (clause, false);
        }

        /// <summary>
        /// Normalizes the equals/value boundary while preserving inline spacing and the value's interior.
        /// A separated value starts one level beyond a leading equals, or at the supplied continuation level
        /// after a trailing equals; a required break applies only after a trailing equals.
        /// </summary>
        /// <example>
        /// Four-space indentation, <c>continuationIndentCount = 2</c>,
        /// <c>leadingEqualsToken = false</c>, and <c>newLineRequired = false</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     int Value =
        ///
        ///   0;
        /// }
        /// // After replacing the clause (Changed = true):
        /// class C
        /// {
        ///     int Value =
        ///         0;
        /// }
        /// </code>
        /// </example>
        private (EqualsValueClauseSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint continuationIndentCount,
            bool leadingEqualsToken,
            bool newLineRequired,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (SyntaxTriviaList trailingTrivia, bool trailingChanged, SyntaxTriviaList leadingTrivia, bool leadingChanged) =
                clause.EqualsToken.ReformatBoundaryTrivia(
                    clause.Value,
                    BoundaryLayout.Structural(
                        indentCount: continuationIndentCount + (leadingEqualsToken ? 1u : 0u),
                        breakRequired: newLineRequired && !leadingEqualsToken
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            if (trailingChanged)
            {
                clause = clause.WithEqualsToken(clause.EqualsToken.WithTrailingTrivia(trailingTrivia));
            }

            if (leadingChanged)
            {
                clause = clause.WithValue(clause.Value.WithLeadingTrivia(leadingTrivia));
            }

            return (clause, trailingChanged || leadingChanged);
        }
    }

    extension(EqualsValueClauseSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this equals value clause's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// =  1
        /// // After:
        /// = 1
        /// ]]></code></example>
        internal (EqualsValueClauseSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this equals value clause's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.EqualsToken) => InlineSeparator.Space,
                _ => null
            };
    }
}
