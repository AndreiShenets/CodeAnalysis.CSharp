using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class BinaryExpressionSyntaxExtensions
{
    /// <summary>A unit with more operands than this chops.</summary>
    private const int ChopOperandLimit = 3;

    /// <summary>A unit whose single-line text is longer than this chops.</summary>
    private const uint ChopTextLimit = 50;

    extension(SyntaxKind kind)
    {
        /// <summary>
        /// Groups binary kinds by precedence level, so one unit never mixes levels. <c>&amp;&amp;</c> and
        /// <c>||</c> share a level to keep a boolean condition together; zero marks a non-binary kind.
        /// </summary>
        /// <example>
        /// <c>AddExpression</c> and <c>SubtractExpression</c> share a level, so <c>a + b - c</c> is one unit;
        /// <c>MultiplyExpression</c> is another, so <c>a + b * c</c> is two.
        /// </example>
        internal int GetBinaryUnitLevel() =>
            kind switch
            {
                SyntaxKind.MultiplyExpression or SyntaxKind.DivideExpression or SyntaxKind.ModuloExpression => 1,
                SyntaxKind.AddExpression or SyntaxKind.SubtractExpression => 2,
                SyntaxKind.LeftShiftExpression
                    or SyntaxKind.RightShiftExpression
                    or SyntaxKind.UnsignedRightShiftExpression
                    => 3,
                SyntaxKind.LessThanExpression
                    or SyntaxKind.LessThanOrEqualExpression
                    or SyntaxKind.GreaterThanExpression
                    or SyntaxKind.GreaterThanOrEqualExpression
                    or SyntaxKind.IsExpression
                    or SyntaxKind.AsExpression
                    => 4,
                SyntaxKind.EqualsExpression or SyntaxKind.NotEqualsExpression => 5,
                SyntaxKind.BitwiseAndExpression => 6,
                SyntaxKind.ExclusiveOrExpression => 7,
                SyntaxKind.BitwiseOrExpression => 8,
                SyntaxKind.LogicalAndExpression or SyntaxKind.LogicalOrExpression => 9,
                SyntaxKind.CoalesceExpression => 10,
                _ => 0
            };
    }

    extension(BinaryExpressionSyntax node)
    {
        /// <summary>
        /// Tests whether a direct child belongs to this binary's unit: a binary of the same level that is not
        /// wrapped in parentheses or any other node.
        /// </summary>
        /// <example>
        /// For <c>a &amp;&amp; b || c</c> the left operand is in the unit; for <c>a &amp;&amp; (b || c)</c> the
        /// parenthesized right operand is not; for <c>a + b * c</c> the <c>*</c> operand is not.
        /// </example>
        internal bool IsUnitMember(SyntaxNode child) =>
            child is BinaryExpressionSyntax binary
            && binary.Kind().GetBinaryUnitLevel() == node.Kind().GetBinaryUnitLevel();

        /// <summary>
        /// Chops this binary's unit: every operator leads its own line at the unit's operator level and each
        /// operator joins its right operand. Only this binary's own left/operator/right boundaries change;
        /// nested members chop through their own visits. A unit chops when it has more than three operands,
        /// its text is longer than fifty characters, any boundary or operand is already multiline, or its line
        /// exceeds the maximum width. Protective trivia keeps an operator trailing and the right operand below it.
        /// </summary>
        /// <example>At default options, with the unit starting at baseline 3:
        /// <code>
        /// // Before:
        /// var ok =
        ///     isA &amp;&amp; isB || isC &amp;&amp; isD;
        /// var few = isA &amp;&amp; isB;
        /// var wrapped =
        ///     isA &amp;&amp;
        ///     isB &amp;&amp; // keep
        ///     isC;
        /// // After:
        /// var ok =
        ///     isA
        ///     &amp;&amp; isB
        ///     || isC
        ///     &amp;&amp; isD;
        /// var few = isA &amp;&amp; isB;
        /// var wrapped =
        ///     isA
        ///     &amp;&amp; isB &amp;&amp; // keep
        ///     isC;
        /// </code></example>
        internal (BinaryExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            BinaryExpressionSyntax root = node.GetUnitRoot(indentationWalker);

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

            BinaryExpressionSyntax result = node;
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
        /// Returns the topmost binary of the unit containing this binary, resolved in its registered context.
        /// Reads only the chain of same-level binary parents; nothing is registered.
        /// </summary>
        /// <example>For the <c>a &amp;&amp; b</c> inside <c>a &amp;&amp; b || c</c>, returns the <c>||</c> binary;
        /// for the one inside <c>(a &amp;&amp; b) || c</c>, returns the <c>&amp;&amp;</c> binary itself.</example>
        internal BinaryExpressionSyntax GetUnitRoot(StructuralHonestyIndentationWalker indentationWalker) =>
            indentationWalker.GetInContext(node).GetContextualUnitRoot();

        /// <summary>
        /// Returns the extra level at which this binary's operators start when they lead a line, beyond the
        /// binary's baseline: one when its unit's first operand does not start its line, so every member of a
        /// unit agrees.
        /// </summary>
        /// <example>
        /// <code>
        /// return isA        // 1: isA follows return
        ///     &amp;&amp; isB;
        /// var ok =
        ///     isA           // 0: isA starts its line
        ///     &amp;&amp; isB;
        /// </code></example>
        internal uint GetOperatorExtraLevel(StructuralHonestyIndentationWalker indentationWalker) =>
            indentationWalker.IsLeading(node.GetUnitRoot(indentationWalker)) ? 0u : 1u;

        /// <summary>Climbs same-level binary parents of a binary already placed in its context.</summary>
        /// <example>For <c>b &amp;&amp; c</c> in <c>a || b &amp;&amp; c</c>, returns the <c>||</c> binary.</example>
        private BinaryExpressionSyntax GetContextualUnitRoot() =>
            node.Parent is BinaryExpressionSyntax parent && parent.IsUnitMember(node)
                ? parent.GetContextualUnitRoot()
                : node;

        /// <summary>
        /// Predicts whether this unit will be multiline after formatting: it is multiline now or it chops.
        /// </summary>
        /// <example>
        /// <c>isA &amp;&amp; isB</c> at default width: false. <c>isA &amp;&amp; isB &amp;&amp; isC &amp;&amp; isD</c>: true,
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
        /// Tests the chop triggers on the unit that starts at this (topmost) binary, counting forward through its
        /// members only; each non-member operand is asked through the multiline prediction dispatcher.
        /// </summary>
        /// <example>
        /// <code>
        /// // true: four operands
        /// isA &amp;&amp; isB &amp;&amp; isC &amp;&amp; isD
        /// // false: two units of two operands each stay inline
        /// value != null &amp;&amp; count &gt; 0
        /// // true: a break inside the unit
        /// isA &amp;&amp;
        ///     isB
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
        /// Accumulates operator count, authored breaks and multiline operands over this binary and its unit members.
        /// Walks the members with an explicit stack, so a long chain's depth does not grow the call stack.
        /// </summary>
        /// <example>
        /// For <c>a &amp;&amp; b || c</c>: two operators, no break, no multiline operand.
        /// </example>
        private void Collect(
            UnitFacts facts,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            Stack<BinaryExpressionSyntax> pending = new([node]);

            while (pending.Count > 0)
            {
                BinaryExpressionSyntax current = pending.Pop();

                facts.Operators++;

                facts.HasBreak |=
                    !current.Left.GetLastToken()
                        .Span
                        .ConnectsOnTheSameLineWith(current.OperatorToken.Span, current.SyntaxTree, cancellationToken)
                    || !current.OperatorToken.Span
                        .ConnectsOnTheSameLineWith(current.Right.GetFirstToken().Span, current.SyntaxTree, cancellationToken);

                foreach (ExpressionSyntax operand in new[] { current.Left, current.Right })
                {
                    if (operand is BinaryExpressionSyntax member && current.IsUnitMember(member))
                    {
                        pending.Push(member);
                    }
                    else
                    {
                        facts.HasMultilineOperand |=
                            operand.WillBeMultiline(options, indentationWalker, cancellationToken);
                    }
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

    extension(BinaryExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this binary expression's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// x  >  0
        /// // After:
        /// x > 0
        /// ]]></code></example>
        internal (BinaryExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this binary expression's direct parts;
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
