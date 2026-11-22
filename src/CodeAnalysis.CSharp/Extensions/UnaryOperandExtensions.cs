using System;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class UnaryOperandExtensions
{
    extension<TNode>(TNode node) where TNode : SyntaxNode
    {
        /// <summary>
        /// Formats the boundary between a unary operand and its operator: a whitespace-only break joins with the inline
        /// <paramref name="separator"/>; protective trivia keeps the second part separated at <paramref
        /// name="indentCount"/> + 1 with structural gaps removed. The containing owner places the node; both parts keep
        /// their interiors.
        /// </summary>
        /// <remarks><paramref name="parts"/> selects the two adjacent parts from the node and from the joined
        /// snapshot, so the second step sees the current tokens.</remarks>
        /// <example>At baseline 2 with default options and <see cref="InlineSeparator.None"/>:
        /// <code>
        /// // Before:
        ///         n = -
        ///
        ///             n;
        /// // After (Changed = true):
        ///         n = -n;
        /// // Before:
        ///         return * // keep
        ///         p;
        /// // After (Changed = true; the comment protects the separation):
        ///         return * // keep
        ///             p;
        /// </code></example>
        internal (TNode Node, bool Changed) ReformatUnaryOperandBoundary(
            Func<TNode, (SyntaxNodeOrToken First, SyntaxNodeOrToken Second)> parts,
            InlineSeparator separator,
            uint indentCount,
            FormattingOptions options,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (SyntaxNodeOrToken first, SyntaxNodeOrToken second) = parts(node);
            SyntaxToken firstEnd = first.LastToken();
            SyntaxToken secondStart = second.FirstToken();

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                firstEnd.JoinWhitespaceOnlyBoundary(second, separator.ToTrivia(), cancellationToken);

            TNode result =
                joined
                    ? node.ReplaceTokens(
                        [firstEnd, secondStart],
                        (original, _) =>
                            original == firstEnd
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    )
                    : node;

            (SyntaxNodeOrToken currentFirst, SyntaxNodeOrToken currentSecond) = parts(result);

            (result, bool separatedChanged) =
                result.ReformatBoundaries(
                    [currentFirst, currentSecond],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, joined || separatedChanged);
        }
    }

    extension(SyntaxNodeOrToken first)
    {
        /// <summary>
        /// Tells whether the boundary from this part to <paramref name="second"/> stays separated after formatting: it
        /// is on different lines and protective trivia prevents the whitespace-only join.
        /// </summary>
        /// <example>
        /// <c>-n</c> and a whitespace-separated <c>-</c> / <c>n</c>: false. <c>- // keep</c> / <c>n</c>: true.
        /// </example>
        internal bool StaysSeparatedFrom(SyntaxNodeOrToken second, CancellationToken cancellationToken)
        {
            SyntaxToken firstEnd = first.LastToken();

            if (firstEnd.Span.ConnectsOnTheSameLineWith(
                    second.FirstToken().Span,
                    firstEnd.SyntaxTree!,
                    cancellationToken
                )
            )
            {
                return false;
            }

            (_, _, bool joinable) = firstEnd.JoinWhitespaceOnlyBoundary(second, default, cancellationToken);

            return !joinable;
        }
    }

    extension(SyntaxNode node)
    {
        /// <summary>
        /// Tells whether this node will be multiline only through continuation lines: protective trivia keeps a
        /// unary operand separated at its baseline + 1, and no part has lines of its own that return to a baseline
        /// (a closer or a chopped operator line). Such a part needs no vertical alignment, so it may stay after a
        /// narrow left part. Read-only.
        /// </summary>
        /// <example>
        /// <code>
        /// string // keep
        ///     s                // true: s only continues the pattern
        /// { Name: "x",
        ///     Age: 1 }         // false: the property pattern chops and } returns to its baseline
        /// string s             // false: single-line
        /// </code></example>
        internal bool WillBeContinuationOnlyMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            return node switch
            {
                DeclarationPatternSyntax pattern => Separated(pattern.Type, pattern.Designation),
                VarPatternSyntax pattern => Separated(pattern.VarKeyword, pattern.Designation),
                UnaryPatternSyntax pattern => Separated(pattern.OperatorToken, pattern.Pattern),
                RelationalPatternSyntax pattern => Separated(pattern.OperatorToken, pattern.Expression),
                ConstantPatternSyntax pattern
                    => pattern.Expression.WillBeContinuationOnlyMultiline(options, indentationWalker, cancellationToken),
                PrefixUnaryExpressionSyntax expression => Separated(expression.OperatorToken, expression.Operand),
                CastExpressionSyntax expression => Separated(expression.CloseParenToken, expression.Expression),
                RefExpressionSyntax expression => Separated(expression.RefKeyword, expression.Expression),
                _ => false
            };

            // Multiline through this boundary's protected separation alone, or through a continuation-only part.
            bool Separated(SyntaxNodeOrToken first, SyntaxNodeOrToken second) =>
                (first.StaysSeparatedFrom(second, cancellationToken) || IsContinuationOnly(first) || IsContinuationOnly(second))
                && IsFlatOrContinuationOnly(first)
                && IsFlatOrContinuationOnly(second);

            bool IsContinuationOnly(SyntaxNodeOrToken part) =>
                part.AsNode() is { } child
                && child.WillBeMultiline(options, indentationWalker, cancellationToken)
                && child.WillBeContinuationOnlyMultiline(options, indentationWalker, cancellationToken);

            bool IsFlatOrContinuationOnly(SyntaxNodeOrToken part) =>
                part.AsNode() is not { } child
                || !child.WillBeMultiline(options, indentationWalker, cancellationToken)
                || child.WillBeContinuationOnlyMultiline(options, indentationWalker, cancellationToken);
        }
    }

    extension(InlineSeparator separator)
    {
        /// <summary>Renders a join separator: one space or nothing.</summary>
        internal SyntaxTriviaList ToTrivia() =>
            separator == InlineSeparator.Space
                ? SyntaxFactory.TriviaList(SyntaxFactory.Space)
                : default;
    }
}
