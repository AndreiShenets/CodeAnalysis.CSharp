using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class CatchFilterClauseSyntaxExtensions
{
    extension(CatchFilterClauseSyntax node)
    {
        /// <summary>
        /// Places the catch filter's parentheses and filter-expression start. Joins a whitespace-only
        /// <c>when</c>/<c>(</c> break with one space; protective trivia keeps <c>(</c> on its own line at the filter
        /// baseline + 1, where the parentheses then take their baseline. Joins a whitespace-only break before an
        /// inline <c>)</c> with no separator. Removes blank lines at these boundaries.
        /// </summary>
        /// <remarks>
        /// Authored breaks after <c>(</c> are preserved at the parentheses baseline + 1 and put <c>)</c> on its own
        /// line at that baseline. A multiline expression or protective trivia before <c>)</c> also starts the
        /// expression on its own line, unless it already starts exactly one indentation level after a line-leading
        /// <c>when</c>, so its continuation lines align with it. Finally, an over-width <c>when</c> line breaks after
        /// <c>(</c> and before <c>)</c> unless the expression follows a narrow left part; a guarded <c>(</c> never
        /// breaks for width. The containing catch clause places <c>when</c>; the expression interior remains
        /// unchanged.
        /// </remarks>
        /// <example>With filter level 3 and default options:
        /// <code>
        /// // Before:
        ///             when
        ///             (a)
        /// // After (Changed = true):
        ///             when (a)
        /// // Before:
        ///             when (a
        ///                 &amp;&amp; b)
        /// // After (Changed = true; the expression interior is unchanged):
        ///             when (
        ///                 a
        ///                 &amp;&amp; b
        ///             )
        /// </code>
        /// </example>
        internal (CatchFilterClauseSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);
            bool leading = indentationWalker.IsLeading(node);

            (SyntaxTriviaList trailing, SyntaxTriviaList leadingTrivia, bool joined) =
                node.WhenKeyword.JoinWhitespaceOnlyBoundary(
                    node.OpenParenToken,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            CatchFilterClauseSyntax result =
                joined
                    ? node.WithWhenKeyword(node.WhenKeyword.WithTrailingTrivia(trailing))
                        .WithOpenParenToken(node.OpenParenToken.WithLeadingTrivia(leadingTrivia))
                    : node;

            bool multilineExpression =
                result.FilterExpression.HasMultilineSpan(cancellationToken)
                || node.FilterExpression.WillBeMultiline(options, indentationWalker, cancellationToken);

            // Protective trivia keeps '(' below the keyword, moving the parentheses one level in.
            uint parenIndentCount =
                result.IsOpenParenInline(cancellationToken)
                    ? indentCount
                    : indentCount + 1;

            (result, bool openerChanged) =
                result.ReformatBoundaries(
                    [result.WhenKeyword, result.OpenParenToken],
                    BoundaryLayout.Structural(parenIndentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            // A separated ')' balances a separated or multiline expression; otherwise a whitespace-only break joins back.
            (result, bool closerJoined) =
                multilineExpression || !result.IsExpressionInline(cancellationToken)
                    ? (result, false)
                    : result.JoinCloseParen(cancellationToken);

            bool closerKeptApart =
                !result.FilterExpression.GetLastToken().Span.ConnectsOnTheSameLineWith(
                    result.CloseParenToken.Span,
                    result.SyntaxTree,
                    cancellationToken
                );

            // An expression one level after a line-leading 'when' aligns with its continuation lines.
            bool expressionAligned =
                leading
                && result.FilterExpression.GetFirstToken().StartsOneIndentLevelAfter(
                    result.WhenKeyword,
                    options,
                    cancellationToken
                );

            (result, bool expressionChanged) =
                result.ReformatBoundaries(
                    [result.OpenParenToken, result.FilterExpression],
                    BoundaryLayout.Structural(
                        parenIndentCount + 1,
                        breakRequired: (multilineExpression || closerKeptApart) && !expressionAligned
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool closerChanged) =
                result.ReformatBoundaries(
                    [result.FilterExpression, result.CloseParenToken],
                    BoundaryLayout.Structural(
                        parenIndentCount,
                        breakRequired:
                            multilineExpression
                            || closerKeptApart
                            || !result.IsExpressionInline(cancellationToken)
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            bool widthChanged = false;

            if (result.CanBreakExpressionForWidth(leading, options, cancellationToken)
                && indentationWalker.IsMaxLineLengthExceeded(node, result, options)
            )
            {
                (result, bool expressionBroken) =
                    result.ReformatBoundaries(
                        [result.OpenParenToken, result.FilterExpression],
                        BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                (result, bool closerBroken) =
                    result.ReformatBoundaries(
                        [result.FilterExpression, result.CloseParenToken],
                        BoundaryLayout.Structural(indentCount, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                widthChanged = expressionBroken || closerBroken;
            }

            return (
                result,
                joined
                || openerChanged
                || closerJoined
                || expressionChanged
                || closerChanged
                || widthChanged
            );
        }

        /// <summary>
        /// Joins a whitespace-only break between the filter expression and <c>)</c> with no separator.
        /// Protective trivia leaves the boundary unchanged; the expression interior is unchanged.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// when (a
        /// )
        /// // After (Changed = true):
        /// when (a)
        /// </code>
        /// <c>when (a // keep</c> followed by <c>)</c> is unchanged.
        /// </example>
        private (CatchFilterClauseSyntax Node, bool Changed) JoinCloseParen(CancellationToken cancellationToken)
        {
            SyntaxToken last = node.FilterExpression.GetLastToken();

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                last.JoinWhitespaceOnlyBoundary(node.CloseParenToken, default, cancellationToken);

            return joined
                ? (
                    node.ReplaceTokens(
                        [last, node.CloseParenToken],
                        (original, _) =>
                            original == last
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    ),
                    true
                )
                : (node, false);
        }

        /// <summary>
        /// Identifies an inline <c>when (expression</c> line whose width break would gain width: the expression
        /// shares the <c>(</c> line, <c>(</c> shares the <c>when</c> line, and the code before the expression is
        /// wider than one indentation level or <c>when</c> does not lead its line.
        /// </summary>
        /// <example>With four-space indentation:
        /// <code>
        /// // when (a)           → true; "when (" is wider than one level
        /// // when // keep
        /// //     (a)            → false; the guarded '(' starts its own line
        /// </code></example>
        private bool CanBreakExpressionForWidth(
            bool leading,
            FormattingOptions options,
            CancellationToken cancellationToken
        ) =>
            node.IsOpenParenInline(cancellationToken)
            && node.IsExpressionInline(cancellationToken)
            && !(leading && node.FilterExpression.GetFirstToken().FollowsNarrowLeftPart(options, cancellationToken));

        /// <summary>Tests whether <c>(</c> shares the <c>when</c> line.</summary>
        /// <example><c>when (a)</c> → true; <c>when // keep</c> followed by <c>(a)</c> → false.</example>
        private bool IsOpenParenInline(CancellationToken cancellationToken) =>
            node.WhenKeyword.Span.ConnectsOnTheSameLineWith(
                node.OpenParenToken.Span,
                node.SyntaxTree,
                cancellationToken
            );

        /// <summary>Tests whether the filter expression starts on the <c>(</c> line.</summary>
        /// <example><c>when (a)</c> → true; <c>when (</c> followed by <c>a</c> → false.</example>
        private bool IsExpressionInline(CancellationToken cancellationToken) =>
            node.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                node.FilterExpression.GetFirstToken().Span,
                node.SyntaxTree,
                cancellationToken
            );
    }
}
