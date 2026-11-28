using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SwitchExpressionArmSyntaxExtensions
{
    extension(SwitchExpressionArmSyntax node)
    {
        /// <summary>
        /// Formats the arm's when-clause start, arrow and result start at the arm baseline A; separated parts use
        /// A + 1. The when clause starts its own line after a multiline or predicted-multiline pattern or when it is
        /// multiline. <c>=&gt;</c> starts its own line after a multiline or predicted-multiline pattern without a when
        /// clause or after a separated when clause.
        /// The arrow/result boundary follows the arrow-clause rules: a missing space is inserted, a leading arrow
        /// joins a whitespace-only separated result, a guarded result uses A + 2, and a multiline result after an
        /// inline arrow starts below it. Width reductions, right to left: <c>=&gt; result</c> moves intact to A + 1,
        /// then the when clause. Pattern, condition and result interiors stay with their owners.
        /// </summary>
        /// <example>At arm level 3 with default options:
        /// <code>
        /// // Before:
        ///             &gt; 0
        ///             and &lt; 99 =&gt; "a"
        /// // After (the pattern interior is unchanged):
        ///             &gt; 0
        ///             and &lt; 99
        ///                 =&gt; "a"
        /// </code>
        /// With max_line_length = 43, <c>int n when n &gt; 9 =&gt; Describe(n),</c> at level 3 moves
        /// <c>=&gt; Describe(n)</c> to its own line at level 4. <c>1 =&gt;  "one"</c> is unchanged.
        /// </example>
        internal (SwitchExpressionArmSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            // The arm's own width reductions precede its children's (right to left), but a child predicts from
            // the current, still overlong line. While those reductions are pending, only already multiline
            // children trigger placement; reconciliation sees them at their reduced positions. Otherwise each
            // child's prediction decides, so a break its owner will join does not count.
            bool armWidthPending =
                !node.ArrowStartsLine(cancellationToken)
                && indentationWalker.IsMaxLineLengthExceeded(node, node, node.EqualsGreaterThanToken, options);

            // Predicted on the supplied node, the walker's cache key, so rewritten copies need no context.
            bool patternWillBeMultiline =
                armWidthPending
                    ? node.Pattern.HasMultilineSpan(cancellationToken)
                    : node.Pattern.WillBeMultiline(options, indentationWalker, cancellationToken);

            bool whenWillBeMultiline =
                node.WhenClause is { } predicted
                && (
                    armWidthPending
                        ? predicted.HasMultilineSpan(cancellationToken)
                        : predicted.WillBeMultiline(options, indentationWalker, cancellationToken)
                );

            bool resultWillBeMultiline =
                armWidthPending
                    ? node.Expression.HasMultilineSpan(cancellationToken)
                    : node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken);

            (SwitchExpressionArmSyntax result, bool changed) =
                node.ReformatParts(
                    options,
                    indentCount,
                    patternWillBeMultiline,
                    whenWillBeMultiline,
                    resultWillBeMultiline,
                    ArmWidthStep.None,
                    newLine,
                    cancellationToken
                );

            if (!result.ArrowStartsLine(cancellationToken)
                && indentationWalker.IsMaxLineLengthExceeded(node, result, result.EqualsGreaterThanToken, options)
            )
            {
                (result, bool arrowMoved) =
                    result.ReformatParts(
                        options,
                        indentCount,
                        patternWillBeMultiline,
                        whenWillBeMultiline,
                        resultWillBeMultiline,
                        ArmWidthStep.Arrow,
                        newLine,
                        cancellationToken
                    );

                changed |= arrowMoved;

                if (result.WhenClause is { } whenClause
                    && !result.WhenStartsLine(cancellationToken)
                    && indentationWalker.IsMaxLineLengthExceeded(node, result, whenClause.WhenKeyword, options)
                )
                {
                    (result, bool whenMoved) =
                        result.ReformatParts(
                            options,
                            indentCount,
                            patternWillBeMultiline,
                            whenWillBeMultiline,
                            resultWillBeMultiline,
                            ArmWidthStep.WhenClause,
                            newLine,
                            cancellationToken
                        );

                    changed |= whenMoved;
                }
            }

            return (result, changed);
        }

        /// <summary>
        /// Predicts whether this arm will be multiline after its own formatting: it already spans lines, its
        /// pattern, when clause or result will, or its line exceeds the maximum width while <c>=&gt;</c> can still
        /// move. Read-only.
        /// </summary>
        /// <example>
        /// <c>1 =&gt; Run(() =&gt; { return 1; })</c> returns true; <c>1 =&gt; "a"</c> at default width returns false.
        /// </example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || node.Pattern.WillBeMultiline(options, indentationWalker, cancellationToken)
            || (
                node.WhenClause is { } whenClause
                && whenClause.WillBeMultiline(options, indentationWalker, cancellationToken)
            )
            || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken)
            || indentationWalker.IsMaxLineLengthExceeded(node, node, node.EqualsGreaterThanToken, options);

        /// <summary>
        /// Places the when clause, arrow and result at the arm-relative levels described by
        /// <see cref="ReformatLayout"/>. <paramref name="widthStep"/> additionally requests the arrow break, or
        /// both the arrow and when-clause breaks.
        /// </summary>
        /// <example>At arm level 3 and <paramref name="widthStep"/> = Arrow:
        /// <code>
        /// // Before:
        ///             int n when n &gt; 9 =&gt; "a"
        /// // After (Changed = true):
        ///             int n when n &gt; 9
        ///                 =&gt; "a"
        /// </code>
        /// With <paramref name="widthStep"/> = None the same arm is unchanged.
        /// </example>
        private (SwitchExpressionArmSyntax Node, bool Changed) ReformatParts(
            FormattingOptions options,
            uint indentCount,
            bool patternWillBeMultiline,
            bool whenWillBeMultiline,
            bool resultWillBeMultiline,
            ArmWidthStep widthStep,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool multilinePattern = patternWillBeMultiline;

            SwitchExpressionArmSyntax result = node;
            bool whenChanged = false;

            if (result.WhenClause is { } whenClause)
            {
                (result, whenChanged) =
                    result.ReformatBoundaries(
                        [result.Pattern, whenClause],
                        BoundaryLayout.Structural(
                            indentCount + 1,
                            breakRequired:
                                widthStep == ArmWidthStep.WhenClause
                                || multilinePattern
                                || whenWillBeMultiline
                        ),
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            bool arrowBreakRequired =
                widthStep != ArmWidthStep.None
                || (
                    result.WhenClause is null
                        ? multilinePattern
                        : result.WhenStartsLine(cancellationToken)
                );

            (result, bool arrowChanged) =
                result.ReformatBoundaries(
                    [result.GetPartBeforeArrow(), result.EqualsGreaterThanToken],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: arrowBreakRequired),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool resultChanged) =
                result.ReformatResult(options, indentCount, resultWillBeMultiline, newLine, cancellationToken);

            return (
                result,
                whenChanged
                || arrowChanged
                || resultChanged
            );
        }

        /// <summary>
        /// Normalizes the arrow/result boundary like an arrow clause at continuation level A + 1. A leading arrow
        /// joins a whitespace-only separated result with one space, and a guarded result then uses A + 2. After an
        /// inline arrow, a multiline or predicted-multiline result starts its own line at A + 1 and other separated
        /// results keep their break without gaps. A missing space between adjacent tokens is inserted.
        /// </summary>
        /// <example>At arm level 3:
        /// <code>
        /// // Before:
        ///             1
        ///                 =&gt;
        ///                 "one"
        /// // After (Changed = true):
        ///             1
        ///                 =&gt; "one"
        /// </code>
        /// <c>1 =&gt; // c</c> above <c>"one"</c> places <c>"one"</c> at level 4.
        /// </example>
        private (SwitchExpressionArmSyntax Node, bool Changed) ReformatResult(
            FormattingOptions options,
            uint indentCount,
            bool resultWillBeMultiline,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool leadingArrow = node.ArrowStartsLine(cancellationToken);
            SwitchExpressionArmSyntax result = node;
            bool joined = false;

            if (leadingArrow)
            {
                (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                    result.EqualsGreaterThanToken.JoinWhitespaceOnlyBoundary(
                        result.Expression,
                        SyntaxFactory.TriviaList(SyntaxFactory.Space),
                        cancellationToken
                    );

                if (changed)
                {
                    result =
                        result.Update(
                            result.Pattern,
                            result.WhenClause,
                            result.EqualsGreaterThanToken.WithTrailingTrivia(trailing),
                            result.Expression.WithLeadingTrivia(leading)
                        );

                    joined = true;
                }
            }

            bool breakRequired = !leadingArrow && resultWillBeMultiline;

            (result, bool boundaryChanged) =
                result.ReformatBoundaries(
                    [result.EqualsGreaterThanToken, result.Expression],
                    BoundaryLayout.Structural(
                        indentCount + (leadingArrow ? 2u : 1u),
                        breakRequired: breakRequired
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            bool spaced = false;

            if (!result.EqualsGreaterThanToken.HasTrailingTrivia && !result.Expression.HasLeadingTrivia)
            {
                result =
                    result.WithEqualsGreaterThanToken(
                        result.EqualsGreaterThanToken.WithTrailingTrivia(SyntaxFactory.Space)
                    );

                spaced = true;
            }

            return (
                result,
                joined
                || boundaryChanged
                || spaced
            );
        }

        /// <summary>Returns the direct part that precedes <c>=&gt;</c>: the when clause if present, else the pattern.</summary>
        /// <example>
        /// <code>
        /// // int n when n &gt; 0 =&gt; "a"  → when n &gt; 0
        /// // 1 =&gt; "a"                 → 1
        /// </code>
        /// </example>
        private SyntaxNode GetPartBeforeArrow() =>
            node.WhenClause is { } whenClause
                ? whenClause
                : node.Pattern;

        /// <summary>Tests whether <c>=&gt;</c> starts its own line after the part before it.</summary>
        /// <example><c>1 =&gt; "a"</c> returns false; <c>1</c> above <c>=&gt; "a"</c> returns true.</example>
        private bool ArrowStartsLine(CancellationToken cancellationToken) =>
            !node.EqualsGreaterThanToken.GetPreviousToken().Span.ConnectsOnTheSameLineWith(
                node.EqualsGreaterThanToken.Span,
                node.SyntaxTree,
                cancellationToken
            );

        /// <summary>Tests whether the when clause starts its own line after the pattern.</summary>
        /// <example><c>int n when n &gt; 0</c> returns false; <c>int n</c> above <c>when n &gt; 0</c> returns true.</example>
        private bool WhenStartsLine(CancellationToken cancellationToken) =>
            node.WhenClause is { } whenClause
            && !node.Pattern.GetLastToken().Span.ConnectsOnTheSameLineWith(
                whenClause.WhenKeyword.Span,
                node.SyntaxTree,
                cancellationToken
            );
    }

    /// <summary>The width reduction requested from <c>ReformatParts</c>, in right-to-left order.</summary>
    private enum ArmWidthStep
    {
        None,
        Arrow,
        WhenClause
    }

    extension(SwitchExpressionArmSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this switch expression arm's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// (0)  when x > -1  =>  1
        /// // After:
        /// (0) when x > -1 => 1
        /// ]]></code></example>
        internal (SwitchExpressionArmSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this switch expression arm's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Pattern) => InlineSeparator.Space,
                _ when left.Is(node.EqualsGreaterThanToken) => InlineSeparator.Space,
                _ when left.Is(node.WhenClause) => InlineSeparator.Space,
                _ => null
            };
    }
}
