using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class EqualsValueClauseSyntaxExtensions
{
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
            && !context.IsMaxLineLengthExceeded(options, tokenOnLine, indentCount, clause.EqualsToken, cancellationToken);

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
            && !context.IsMaxLineLengthExceeded(options, tokenOnLine, clause.EqualsToken, cancellationToken);

        /// <summary>
        /// Tests whether this clause can supply a split after an inline trailing equals on the token's line.
        /// A leading equals, an already separated value or protected equals trivia cannot.
        /// </summary>
        /// <example>
        /// <code>
        /// // Input: int Value = 1; Result: true.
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
                && tokenOnLine.Span.ConnectsOnTheSameLineWith(equalsToken.Span, clause.SyntaxTree, cancellationToken)
                && equalsToken.TrailingTrivia.All(static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia));
        }

        /// <summary>
        /// Formats only the equals/value boundary after the host establishes clause placement.
        /// Normalizes a separated value start, then moves the value below a non-leading equals when
        /// the value is multiline or the full line exceeds the maximum width.
        /// Inline spacing, an authored leading equals, the value's interior, and both host-owned
        /// exterior boundaries remain unchanged.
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

            (EqualsValueClauseSyntax result, bool changed) =
                clause.Reformat(options, continuationIndentCount, leadingEquals, false, newLine, cancellationToken);

            bool expanded = false;

            if (!leadingEquals
                && (
                    result.HasMultilineSpan(cancellationToken)
                    || indentationWalker.IsMaxLineLengthExceeded(clause, result, options)
                )
            )
            {
                (result, expanded) =
                    result.Reformat(options, continuationIndentCount, false, true, newLine, cancellationToken);
            }

            return (result, changed || expanded);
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
}
