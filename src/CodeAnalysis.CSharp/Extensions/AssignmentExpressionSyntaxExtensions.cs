using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class AssignmentExpressionSyntaxExtensions
{
    extension(AssignmentExpressionSyntax node)
    {
        /// <summary>
        /// Formats the assignment target / operator and operator / value boundaries for every assignment kind.
        /// An operator alone on its line joins the target, or else the value, at a whitespace-only boundary.
        /// A separated operator starts at the assignment baseline + 1, and a multiline target moves its operator
        /// there, taking a value it trailed across a whitespace-only break along. A separated value starts one level beyond
        /// a trailing operator, two levels beyond the baseline after a leading operator, or at the enclosing target's
        /// level for a chained-assignment target. A multiline or over-width value moves below a trailing operator,
        /// unless width alone cannot gain after a narrow target. The containing owner places the assignment's start
        /// and end; operand interiors and inline spacing stay unchanged.
        /// </summary>
        /// <example>At assignment baseline 2 with default options and max_line_length = 20:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M(int a, int b, int total)
        ///     {
        ///         a
        ///             +=
        ///
        ///       1;
        ///
        ///         total = 1234567;
        ///
        ///         a =
        ///             b =
        ///                 a = 1;
        ///     }
        /// }
        /// // After:
        /// class C
        /// {
        ///     void M(int a, int b, int total)
        ///     {
        ///         a +=
        ///             1;
        ///
        ///         total =
        ///             1234567;
        ///
        ///         a =
        ///             b =
        ///             a = 1;
        ///     }
        /// }
        /// // Before and after (unchanged: an authored leading operator keeps its inline value):
        ///         a
        ///             = "A string longer than the configured limit";
        /// </code></example>
        internal (AssignmentExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            // Asked without a maximum width: width reductions run right to left, so a target such as a[row] does not
            // predict chopping from the overlong right-hand side before the value moves below the operator.
            bool targetMultiline =
                node.Left.WillBeMultiline(
                    options.WithoutLineLimit(),
                    indentationWalker,
                    cancellationToken
                );

            (AssignmentExpressionSyntax result, bool joined) = node.JoinLoneOperator(targetMultiline, cancellationToken);

            // A target that would chop only for its line up to the trailing operator moves the operator below it
            // instead, before the value is laid out; the target's own line then fits.
            //     flags[i + 1000000]
            //         = i + 1
            //             < flags.Length;
            bool operatorMovesForWidth =
                !targetMultiline && node.WillTargetChopForWidth(options, indentationWalker, indentCount, newLine, cancellationToken);

            targetMultiline |= operatorMovesForWidth;

            (result, bool operatorChanged) =
                result.ReformatBoundaries(
                    [result.Left, result.OperatorToken],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: targetMultiline),
                    options,
                    newLine,
                    cancellationToken
                );

            // Read after the operator boundary: a multiline target has just moved its operator to its own line,
            // which must keep its value inline instead of pushing it below the operator.
            //     [
            //         first,
            //         second
            //     ]
            //         = 1    // leading operator: the value stays inline, at baseline + 2 if separated
            bool leadingOperator =
                !result.Left.GetLastToken()
                    .Span
                    .ConnectsOnTheSameLineWith(result.OperatorToken.Span, result.SyntaxTree, cancellationToken);

            uint rightIndentCount =
                leadingOperator
                    ? indentCount + 2
                    : node.GetTrailingRightIndentCount(indentationWalker, indentCount, cancellationToken);

            bool rightInline =
                result.OperatorToken.Span.ConnectsOnTheSameLineWith(
                    result.Right.GetFirstToken().Span,
                    result.SyntaxTree,
                    cancellationToken
                );

            bool valueJoined = false;

            // An operator that has just moved below a multiline target would otherwise be alone on its line; its
            // value follows it across a whitespace-only break.
            if (operatorChanged && leadingOperator && !rightInline)
            {
                (result, valueJoined) = result.JoinValueToOperator(cancellationToken);
                rightInline = valueJoined;
            }

            bool breakRequired =
                !leadingOperator
                && rightInline
                && (
                    node.Right.WillBeMultiline(options, indentationWalker, cancellationToken)
                    || node.CanSplitForWidth(result, options, indentationWalker, cancellationToken)
                );

            (result, bool rightChanged) =
                result.ReformatBoundaries(
                    [result.OperatorToken, result.Right],
                    BoundaryLayout.Structural(rightIndentCount, breakRequired),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, joined || operatorChanged || valueJoined || rightChanged);
        }

        /// <summary>
        /// Joins an operator that is alone on its line to the target with one space when that boundary is
        /// whitespace-only, otherwise to the value. A multiline target keeps its operator below it, so then only the
        /// value can join. Protective trivia on both sides keeps it alone.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// a
        ///     /=
        ///         1;
        /// a // keep
        ///     /=
        ///         1;
        /// // After (Changed = true for both):
        /// a /=
        ///         1;
        /// a // keep
        ///     /= 1;
        /// // Before and after (unchanged: code follows the operator on its line):
        /// a
        ///     /= 1;
        /// </code></example>
        private (AssignmentExpressionSyntax Node, bool Changed) JoinLoneOperator(
            bool targetMultiline,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken targetEnd = node.Left.GetLastToken();
            SyntaxToken operatorToken = node.OperatorToken;
            SyntaxToken valueStart = node.Right.GetFirstToken();

            if (targetEnd.Span.ConnectsOnTheSameLineWith(operatorToken.Span, node.SyntaxTree, cancellationToken)
                || operatorToken.Span.ConnectsOnTheSameLineWith(valueStart.Span, node.SyntaxTree, cancellationToken)
            )
            {
                return (node, false);
            }

            SyntaxTriviaList space = SyntaxFactory.TriviaList(SyntaxFactory.Space);

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                targetMultiline
                    ? (default, default, false)
                    : targetEnd.JoinWhitespaceOnlyBoundary(operatorToken, space, cancellationToken);

            SyntaxToken preceding = targetEnd;
            SyntaxToken following = operatorToken;

            if (!joined)
            {
                (trailing, leading, joined) =
                    operatorToken.JoinWhitespaceOnlyBoundary(node.Right, space, cancellationToken);

                preceding = operatorToken;
                following = valueStart;
            }

            return joined
                ? (
                    node.ReplaceTokens(
                        [preceding, following],
                        (original, _) =>
                            original == preceding
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    ),
                    true
                )
                : (node, false);
        }

        /// <summary>
        /// Joins the value to the operator with one space when only whitespace separates them; protective trivia
        /// keeps the value on its own line.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        ///     )
        ///         =
        ///             values
        /// // After (Changed = true):
        ///     )
        ///         = values
        /// </code></example>
        private (AssignmentExpressionSyntax Node, bool Changed) JoinValueToOperator(CancellationToken cancellationToken)
        {
            SyntaxToken operatorToken = node.OperatorToken;
            SyntaxToken valueStart = node.Right.GetFirstToken();

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                operatorToken.JoinWhitespaceOnlyBoundary(
                    node.Right,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            return joined
                ? (
                    node.ReplaceTokens(
                        [operatorToken, valueStart],
                        (original, _) =>
                            original == operatorToken
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    ),
                    true
                )
                : (node, false);
        }

        /// <summary>
        /// Predicts that the target would chop only for width: the operator trails it, the target's line up to that
        /// operator exceeds the limit once the value is separated, and the target will be multiline at width.
        /// The caller then moves the operator below the target instead.
        /// </summary>
        /// <example>At baseline 2 with max_line_length = 27, <c>flags[i + 1000000] =</c> is 28 columns: true.
        /// <c>a[row] = "A string longer than the limit"</c>: false, since <c>a[row] =</c> fits once the value
        /// moves below the operator.</example>
        private bool WillTargetChopForWidth(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (
                !node.Left
                    .GetLastToken()
                    .Span
                    .ConnectsOnTheSameLineWith(
                        node.OperatorToken.Span,
                        node.SyntaxTree,
                         cancellationToken
                     )
            )
            {
                return false;
            }

            (AssignmentExpressionSyntax separated, _) =
                node.ReformatBoundaries(
                    [node.OperatorToken, node.Right],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

            return indentationWalker.IsMaxLineLengthExceeded(node, separated, separated.OperatorToken, options)
                && node.Left.WillBeMultiline(options, indentationWalker, cancellationToken);
        }

        /// <summary>
        /// Resolves the value's level after a trailing operator. An already-separated value takes its structural
        /// level from the walker; an inline value about to move uses the assignment baseline + 1, or the baseline
        /// itself when the value is an assignment and this assignment is the value of its direct parent assignment.
        /// </summary>
        /// <example>At baseline 3 for <c>second</c> below, an inline <c>third = 1</c> moves to level 3, while the
        /// inline value of an outermost assignment moves to its baseline + 1:
        /// <code>
        /// first =
        ///     second = third = 1;
        /// </code></example>
        private uint GetTrailingRightIndentCount(
            StructuralHonestyIndentationWalker indentationWalker,
            uint indentCount,
            CancellationToken cancellationToken
        )
        {
            if (!node.OperatorToken.Span.ConnectsOnTheSameLineWith(
                    node.Right.GetFirstToken().Span,
                    node.SyntaxTree,
                    cancellationToken
                )
            )
            {
                return indentationWalker.GetIndentCount(node.Right);
            }

            AssignmentExpressionSyntax contextual = indentationWalker.GetInContext(node);

            bool chainedTarget =
                contextual.Right is AssignmentExpressionSyntax
                && contextual.Parent is AssignmentExpressionSyntax parent
                && parent.Right == contextual;

            return chainedTarget ? indentCount : indentCount + 1;
        }

        /// <summary>
        /// Predicts whether this assignment will be multiline after its own formatting: a break remains between its
        /// own parts, its target or value will be multiline, or width will separate its value from its trailing
        /// operator at its current position. A break inside a part that the part's owner will join does not count.
        /// Read-only.
        /// </summary>
        /// <example><c>X = F(value</c> / <c>: 1)</c> returns false, since the colon break joins;
        /// <c>X = () =&gt; { return 1; }</c> returns true.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || node.CanSplitForWidth(node, options, indentationWalker, cancellationToken);

        /// <summary>
        /// Tests whether width allows separating an inline value from its trailing operator: the operator's line, with
        /// the value's joinable breaks joined, exceeds the limit, the operator has only whitespace after it, and the
        /// code before the value is wider than one indentation level.
        /// </summary>
        /// <example>At baseline 2 with max_line_length = 30:
        /// <code>
        /// // total += "A string longer than the limit";  → true
        /// // ab = "A string longer than the limit";     → false; "ab =" is a narrow left part
        /// // total += /* c */ "A string longer than";   → false; the comment protects the boundary
        /// </code></example>
        private bool CanSplitForWidth(
            AssignmentExpressionSyntax candidate,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            candidate.OperatorToken.TrailingTrivia.All(static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia))
            && !indentationWalker.FollowsNarrowLeftPart(node, candidate, candidate.Right.GetFirstToken(), options)
            && (
                indentationWalker.IsMaxLineLengthExceeded(node, candidate, candidate.OperatorToken, options)
                // Callers rule out a value that will be multiline first, so its breaks join and it measures as joined.
                || (
                    candidate.Right.HasMultilineSpan(cancellationToken)
                    && indentationWalker.IsJoinedMaxLineLengthExceeded(
                        node,
                        candidate,
                        candidate.OperatorToken,
                        candidate.Right.GetLastToken(),
                        options
                    )
                )
            );
    }

    extension(AssignmentExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this assignment expression's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// a  =  1
        /// // After:
        /// a = 1
        /// ]]></code></example>
        internal (AssignmentExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this assignment expression's direct parts;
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
