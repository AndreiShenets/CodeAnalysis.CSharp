using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class BinaryPatternSyntaxExtensions
{
    /// <summary>A unit with more operands than this chops.</summary>
    private const int ChopOperandLimit = 3;

    /// <summary>A unit whose single-line text is longer than this chops.</summary>
    private const uint ChopTextLimit = 50;

    extension(BinaryPatternSyntax node)
    {
        /// <summary>
        /// Chops this binary pattern's unit like a binary expression unit: every <c>and</c>/<c>or</c> leads its own
        /// line at the unit's operator level and joins its right operand. Only this pattern's own
        /// left/operator/right boundaries change; nested members chop through their own visits. A unit chops when
        /// it has more than three operands, its text is longer than fifty characters, any boundary or operand is
        /// already multiline, or its line exceeds the maximum width. Protective trivia keeps an operator trailing
        /// and the right operand below it. Parenthesized and <c>not</c> patterns are single operands.
        /// </summary>
        /// <example>At arm baseline 3 with default options:
        /// <code>
        /// // Before:
        ///             &gt; 0 and &lt; 10 or &gt; 100 and &lt; 200 =&gt; "a",
        /// // After (the arm then moves its arrow):
        ///             &gt; 0
        ///             and &lt; 10
        ///             or &gt; 100
        ///             and &lt; 200
        ///                 =&gt; "a",
        /// // Before and after (unchanged):
        ///             &gt; 0 and &lt; 10 =&gt; "b",
        /// </code></example>
        internal (BinaryPatternSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            BinaryPatternSyntax root = node.GetUnitRoot(indentationWalker);

            if (!root.WillChop(options, indentationWalker, cancellationToken))
            {
                return (node, false);
            }

            uint indentCount = indentationWalker.GetIndentCount(node) + node.GetOperatorExtraLevel(indentationWalker);

            SyntaxToken operatorToken = node.OperatorToken;
            SyntaxToken leftEnd = node.Left.GetLastToken();
            SyntaxToken rightStart = node.Right.GetFirstToken();

            bool operatorInline =
                leftEnd.Span.ConnectsOnTheSameLineWith(operatorToken.Span, node.SyntaxTree, cancellationToken);

            bool rightInline =
                operatorToken.Span.ConnectsOnTheSameLineWith(rightStart.Span, node.SyntaxTree, cancellationToken);

            BinaryPatternSyntax result = node;
            bool changed = false;
            bool operatorStaysTrailing = false;

            if (!rightInline)
            {
                (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                    operatorToken.JoinWhitespaceOnlyBoundary(
                        node.Right,
                        SyntaxFactory.TriviaList(SyntaxFactory.Space),
                        cancellationToken
                    );

                if (joined)
                {
                    result =
                        node.ReplaceTokens(
                            [operatorToken, rightStart],
                            (original, _) =>
                                original == operatorToken
                                    ? original.WithTrailingTrivia(trailing)
                                    : original.WithLeadingTrivia(leading)
                        );

                    changed = true;
                }
                else
                {
                    operatorStaysTrailing = operatorInline;
                }
            }

            if (!operatorStaysTrailing)
            {
                (result, bool operatorChanged) =
                    result.ReformatBoundaries(
                        [result.Left, result.OperatorToken],
                        BoundaryLayout.Structural(indentCount, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                changed |= operatorChanged;
            }

            (result, bool rightChanged) =
                result.ReformatBoundaries(
                    [result.OperatorToken, result.Right],
                    BoundaryLayout.Structural(indentCount, operatorStaysTrailing),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, changed || rightChanged);
        }

        /// <summary>
        /// Returns the topmost binary pattern of the unit containing this pattern, resolved in its registered
        /// context. <c>and</c> and <c>or</c> share one unit; a parenthesized or <c>not</c> pattern wraps a separate
        /// unit. Reads only the chain of binary-pattern parents; nothing is registered.
        /// </summary>
        /// <example>
        /// For the <c>&gt; 0 and &lt; 10</c> inside <c>&gt; 0 and &lt; 10 or 20</c>, returns the <c>or</c> pattern; for
        /// the one inside <c>(&gt; 0 and &lt; 10) or 20</c>, returns the <c>and</c> pattern itself.
        /// </example>
        internal BinaryPatternSyntax GetUnitRoot(StructuralHonestyIndentationWalker indentationWalker) =>
            indentationWalker.GetInContext(node).GetContextualUnitRoot();

        /// <summary>
        /// Returns the extra level at which this pattern's operators start when they lead a line, beyond the
        /// pattern's baseline: one when its unit's first operand does not start its line and does not follow a
        /// leading <c>is</c>, so every member of a unit agrees.
        /// </summary>
        /// <example>
        /// <code>
        /// &gt; 0             // 0: arm-leading
        /// and &lt; 10
        /// return value
        ///     is &gt; 0      // 0: after a leading is, operators align with is
        ///     and &lt; 10;
        /// not (&gt; 0        // 1: after not (
        ///     and &lt; 10)
        /// </code></example>
        internal uint GetOperatorExtraLevel(StructuralHonestyIndentationWalker indentationWalker)
        {
            BinaryPatternSyntax root = node.GetUnitRoot(indentationWalker);

            return indentationWalker.IsLeading(root)
                || (
                    root.Parent is IsPatternExpressionSyntax isPattern
                    && isPattern.Pattern == root
                    && indentationWalker.IsLeading(isPattern.IsKeyword)
                )
                    ? 0u
                    : 1u;
        }

        /// <summary>Climbs binary-pattern parents of a pattern already placed in its context.</summary>
        /// <example>
        /// For <c>&gt; 0 and &lt; 10</c> in <c>&gt; 0 and &lt; 10 or 20</c>, returns the <c>or</c> pattern.
        /// </example>
        private BinaryPatternSyntax GetContextualUnitRoot() =>
            node.Parent is BinaryPatternSyntax parent
                ? parent.GetContextualUnitRoot()
                : node;

        /// <summary>
        /// Predicts whether this unit will be multiline after formatting: it is multiline now or it chops.
        /// </summary>
        /// <example>
        /// <c>&gt; 0 and &lt; 10</c> at default width: false. <c>&gt; 0 and &lt; 10 or &gt; 100 and &lt; 200</c>: true,
        /// four operands.
        /// </example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || node.WillChop(options, indentationWalker, cancellationToken);

        /// <summary>
        /// Tests the chop triggers on the unit that starts at this (topmost) binary pattern, counting forward
        /// through its members only; each non-member operand is asked through the multiline prediction dispatcher.
        /// </summary>
        /// <example>
        /// <code>
        /// &gt; 0 and &lt; 10 or &gt; 100 and &lt; 200   // true: four operands
        /// (&gt; 0 and &lt; 10) or 100               // false: two operands; the parentheses wrap a separate unit
        /// &gt; 0 and
        ///     &lt; 10                             // true: a break inside the unit
        /// </code></example>
        private bool WillChop(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            UnitFacts facts = new();

            node.Collect(facts, options, indentationWalker, cancellationToken);

            return facts.Operators + 1 > ChopOperandLimit
                || facts.HasBreak
                || facts.HasMultilineOperand
                // Breaks that stay are caught by the other triggers, so the range measures as joined.
                || node.GetFirstToken().IsJoinedSyntaxWidthExceeded(
                    node.GetLastToken(),
                    ChopTextLimit,
                    options.IndentSize,
                    cancellationToken
                )
                || indentationWalker.IsMaxLineLengthExceeded(node, node, options)
                || (
                    node.HasMultilineSpan(cancellationToken)
                    && indentationWalker.IsJoinedMaxLineLengthExceeded(
                        node,
                        node,
                        node.GetFirstToken(),
                        node.GetLastToken(),
                        options
                    )
                );
        }

        /// <summary>
        /// Accumulates operator count, authored breaks and multiline operands over this pattern and its unit
        /// members.
        /// </summary>
        /// <example>For <c>&gt; 0 and &lt; 10 or 20</c>: two operators, no break, no multiline operand.</example>
        private void Collect(
            UnitFacts facts,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            facts.Operators++;

            facts.HasBreak |=
                !node.Left.GetLastToken()
                    .Span
                    .ConnectsOnTheSameLineWith(node.OperatorToken.Span, node.SyntaxTree, cancellationToken)
                || !node.OperatorToken.Span
                    .ConnectsOnTheSameLineWith(node.Right.GetFirstToken().Span, node.SyntaxTree, cancellationToken);

            foreach (PatternSyntax operand in new[] { node.Left, node.Right })
            {
                if (operand is BinaryPatternSyntax member)
                {
                    member.Collect(facts, options, indentationWalker, cancellationToken);
                }
                else
                {
                    facts.HasMultilineOperand |=
                        operand.WillBeMultiline(options, indentationWalker, cancellationToken);
                }
            }
        }
    }

    private sealed class UnitFacts
    {
        internal int Operators { get; set; }

        internal bool HasBreak { get; set; }

        internal bool HasMultilineOperand { get; set; }
    }

    extension(BinaryPatternSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this binary pattern's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// 2  or  3
        /// // After:
        /// 2 or 3
        /// ]]></code></example>
        internal (BinaryPatternSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this binary pattern's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Left) => InlineSeparator.Space,
                _ when left.Is(node.OperatorToken) => InlineSeparator.Space,
                _ => null
            };
    }
}
