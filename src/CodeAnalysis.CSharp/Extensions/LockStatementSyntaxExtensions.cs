using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class LockStatementSyntaxExtensions
{
    extension(LockStatementSyntax node)
    {
        /// <summary>
        /// Places the lock statement's parentheses, expression start and embedded statement.
        /// Joins a whitespace-only <c>lock</c>/<c>(</c> break with one space; protective trivia keeps <c>(</c>
        /// on its own line at the statement baseline + 1, where the parentheses then take their baseline.
        /// The body always starts its own line: a block or a stacked lock statement at the statement baseline,
        /// any other statement, including an empty one, at baseline + 1.
        /// Removes blank lines at these boundaries; standalone comments use the following part's baseline.
        /// </summary>
        /// <remarks>
        /// Authored breaks after <c>(</c> and before <c>)</c> are preserved, using baseline + 1 and baseline.
        /// A multiline expression puts <c>)</c> on its own line and also starts the expression on its own line,
        /// unless it already starts exactly one indentation level after a line-leading <c>lock</c>, so its
        /// continuation lines align with it. Finally, an over-width header line breaks after <c>(</c> and
        /// before <c>)</c> unless the expression follows a narrow left part.
        /// The containing owner places the statement start; expression, block and nested statement interiors
        /// remain unchanged.
        /// </remarks>
        /// <example>With statement level 2 and default options:
        /// <code>
        /// // Before:
        ///         lock
        ///             (a) M();
        /// // After (Changed = true):
        ///         lock (a)
        ///             M();
        /// // Before:
        ///         lock (a)
        ///             lock (b)
        ///             {
        ///             }
        /// // After (Changed = true; the nested lock places its own body):
        ///         lock (a)
        ///         lock (b)
        ///         {
        ///         }
        /// // Before:
        ///         lock (a
        ///             ?? b) M();
        /// // After (Changed = true; the expression interior is unchanged):
        ///         lock (
        ///             a
        ///             ?? b
        ///         )
        ///             M();
        /// </code>
        /// </example>
        internal (LockStatementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);
            bool leading = indentationWalker.IsLeading(node);

            (SyntaxTriviaList trailing, SyntaxTriviaList leadingTrivia, bool joined) =
                node.LockKeyword.JoinWhitespaceOnlyBoundary(
                    node.OpenParenToken,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            LockStatementSyntax result =
                joined
                    ? node.WithLockKeyword(node.LockKeyword.WithTrailingTrivia(trailing))
                        .WithOpenParenToken(node.OpenParenToken.WithLeadingTrivia(leadingTrivia))
                    : node;

            bool multilineExpression =
                result.Expression.HasMultilineSpan(cancellationToken)
                || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken);

            // A expression one level after a line-leading 'lock' aligns with its continuation lines.
            bool expressionAligned =
                leading
                && result.Expression.GetFirstToken().StartsOneIndentLevelAfter(
                    result.LockKeyword,
                    options,
                    cancellationToken
                );

            // Protective trivia keeps '(' below the keyword, moving the parentheses one level in.
            uint parenIndentCount =
                result.LockKeyword.Span.ConnectsOnTheSameLineWith(
                    result.OpenParenToken.Span,
                    result.SyntaxTree,
                    cancellationToken
                )
                    ? indentCount
                    : indentCount + 1;

            (result, bool openerChanged) =
                result.ReformatBoundaries(
                    [result.LockKeyword, result.OpenParenToken],
                    BoundaryLayout.Structural(parenIndentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool expressionChanged) =
                result.ReformatBoundaries(
                    [result.OpenParenToken, result.Expression],
                    BoundaryLayout.Structural(
                        parenIndentCount + 1,
                        breakRequired: multilineExpression && !expressionAligned
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            // A separated ')' balances a separated expression; otherwise a whitespace-only break joins back.
            bool closerSeparated =
                multilineExpression
                || !result.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                    result.Expression.GetFirstToken().Span,
                    result.SyntaxTree,
                    cancellationToken
                );

            (result, bool closerJoined) =
                closerSeparated
                    ? (result, false)
                    : result.JoinCloseParen(cancellationToken);

            (result, bool closerChanged) =
                result.ReformatBoundaries(
                    [result.Expression, result.CloseParenToken],
                    BoundaryLayout.Structural(parenIndentCount, breakRequired: closerSeparated),
                    options,
                    newLine,
                    cancellationToken
                );

            // Stacked lock statements share the outer statement's baseline.
            uint statementIndentCount =
                result.Statement is BlockSyntax or LockStatementSyntax
                    ? indentCount
                    : indentCount + 1;

            (result, bool statementChanged) =
                result.ReformatBoundaries(
                    [result.CloseParenToken, result.Statement],
                    BoundaryLayout.Structural(statementIndentCount, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

            bool widthChanged = false;

            // Measured last: the body always starts its own line, so only the header line remains.
            if (result.CanBreakExpressionForWidth(leading, options, cancellationToken)
                && indentationWalker.IsMaxLineLengthExceeded(node, result, options)
            )
            {
                (result, bool expressionBroken) =
                    result.ReformatBoundaries(
                        [result.OpenParenToken, result.Expression],
                        BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                (result, bool closerBroken) =
                    result.ReformatBoundaries(
                        [result.Expression, result.CloseParenToken],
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
                || expressionChanged
                || closerJoined
                || closerChanged
                || statementChanged
                || widthChanged
            );
        }

        /// <summary>
        /// Joins a whitespace-only break between the expression and <c>)</c> with no separator.
        /// Protective trivia leaves the boundary unchanged; the expression interior is unchanged.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// lock (a ?? b
        /// )
        /// // After (Changed = true):
        /// lock (a ?? b)
        /// </code>
        /// <c>lock (a ?? b // keep</c> followed by <c>)</c> is unchanged.
        /// </example>
        private (LockStatementSyntax Node, bool Changed) JoinCloseParen(CancellationToken cancellationToken)
        {
            SyntaxToken last = node.Expression.GetLastToken();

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
        /// Identifies an inline <c>lock (expression</c> header line whose width break would gain width: the
        /// expression shares the <c>(</c> line, <c>(</c> shares the <c>lock</c> line, and the code before the
        /// expression is wider than one indentation level or the <c>lock</c> does not lead its line.
        /// </summary>
        /// <example>With four-space indentation:
        /// <code>
        /// // lock (a ?? b)  → true; "lock (" is wider than one level
        /// // lock (
        /// //     a ?? b      → false; the expression already starts its own line
        /// </code></example>
        private bool CanBreakExpressionForWidth(
            bool leading,
            FormattingOptions options,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken expressionStart = node.Expression.GetFirstToken();

            bool openerInline =
                node.LockKeyword.Span.ConnectsOnTheSameLineWith(
                    node.OpenParenToken.Span,
                    node.SyntaxTree,
                    cancellationToken
                );

            bool expressionInline =
                node.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                    expressionStart.Span,
                    node.SyntaxTree,
                    cancellationToken
                );

            return openerInline
                && expressionInline
                && !(leading && expressionStart.FollowsNarrowLeftPart(options, cancellationToken));
        }
    }
}
