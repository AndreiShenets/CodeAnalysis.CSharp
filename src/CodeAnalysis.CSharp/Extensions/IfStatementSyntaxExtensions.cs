using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class IfStatementSyntaxExtensions
{
    extension(IfStatementSyntax node)
    {
        /// <summary>
        /// Places the if statement's parentheses, condition start, embedded statement and else clause.
        /// Joins a whitespace-only <c>if</c>/<c>(</c> break with one space; protective trivia keeps <c>(</c>
        /// on its own line at the statement baseline + 1, where the parentheses then take their baseline.
        /// The body and else always start their own lines:
        /// a block and <c>else</c> at the statement baseline, any other statement at baseline + 1.
        /// Removes blank lines at these boundaries; standalone comments use the following part's baseline.
        /// </summary>
        /// <remarks>
        /// Authored breaks after <c>(</c> and before <c>)</c> are preserved, using baseline + 1 and baseline.
        /// A multiline condition puts <c>)</c> on its own line and also starts the condition on its own line,
        /// unless it already starts exactly one indentation level after a line-leading <c>if</c>
        /// (<c>if (</c> with <c>indent_size = 4</c>), so its continuation lines align with it. The leading query
        /// uses the walker's available context, so <c>else if</c> and <c>label: if</c> are not leading.
        /// Finally, an over-width header line breaks after <c>(</c> and before <c>)</c> unless the condition
        /// follows a narrow left part such as a line-leading <c>if (</c>.
        /// The containing owner places the statement start; condition, block, nested statement and else-clause
        /// interiors remain unchanged.
        /// </remarks>
        /// <example>With statement level 2 and default options:
        /// <code>
        /// // Before:
        ///         if
        ///             (a) return; else { }
        /// // After (Changed = true):
        ///         if (a)
        ///             return;
        ///         else { }
        /// // Before:
        ///         if // keep
        ///             (a
        ///                 &amp;&amp; b) return;
        /// // After (Changed = true; the condition interior is unchanged):
        ///         if // keep
        ///             (
        ///                 a
        ///                 &amp;&amp; b
        ///             )
        ///             return;
        /// </code>
        /// </example>
        internal (IfStatementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);
            bool leading = indentationWalker.IsLeading(node);

            (SyntaxTriviaList trailing, SyntaxTriviaList leadingTrivia, bool joined) =
                node.IfKeyword.JoinWhitespaceOnlyBoundary(
                    node.OpenParenToken,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            IfStatementSyntax result =
                joined
                    ? node.WithIfKeyword(node.IfKeyword.WithTrailingTrivia(trailing))
                        .WithOpenParenToken(node.OpenParenToken.WithLeadingTrivia(leadingTrivia))
                    : node;

            bool multilineCondition =
                result.Condition.HasMultilineSpan(cancellationToken)
                || node.Condition.WillBeMultiline(options, indentationWalker, cancellationToken);

            // A condition one level after a line-leading 'if' aligns with its continuation lines.
            bool conditionAligned =
                leading
                && result.Condition.GetFirstToken().StartsOneIndentLevelAfter(
                    result.IfKeyword,
                    options,
                    cancellationToken
                );

            // Protective trivia keeps '(' below the keyword, moving the parentheses one level in.
            uint parenIndentCount =
                result.IfKeyword.Span.ConnectsOnTheSameLineWith(
                    result.OpenParenToken.Span,
                    result.SyntaxTree,
                    cancellationToken
                )
                    ? indentCount
                    : indentCount + 1;

            (result, bool openerChanged) =
                result.ReformatBoundaries(
                    [result.IfKeyword, result.OpenParenToken],
                    BoundaryLayout.Structural(parenIndentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool conditionChanged) =
                result.ReformatBoundaries(
                    [result.OpenParenToken, result.Condition],
                    BoundaryLayout.Structural(
                        parenIndentCount + 1,
                        breakRequired: multilineCondition && !conditionAligned
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            // A separated ')' balances a separated condition; otherwise a whitespace-only break joins back.
            bool closerSeparated =
                multilineCondition
                || !result.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                    result.Condition.GetFirstToken().Span,
                    result.SyntaxTree,
                    cancellationToken
                );

            (result, bool closerJoined) =
                closerSeparated
                    ? (result, false)
                    : result.JoinCloseParen(cancellationToken);

            (result, bool closerChanged) =
                result.ReformatBoundaries(
                    [result.Condition, result.CloseParenToken],
                    BoundaryLayout.Structural(parenIndentCount, breakRequired: closerSeparated),
                    options,
                    newLine,
                    cancellationToken
                );

            uint statementIndentCount =
                result.Statement is BlockSyntax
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

            bool elseChanged = false;

            if (result.Else is { } elseClause)
            {
                (result, elseChanged) =
                    result.ReformatBoundaries(
                        [result.Statement, elseClause],
                        BoundaryLayout.Structural(indentCount, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            bool widthChanged = false;

            // Measured last: the body and else always start their own lines, so only the header line remains.
            if (result.CanBreakConditionForWidth(leading, options, cancellationToken)
                && indentationWalker.IsMaxLineLengthExceeded(node, result, options)
            )
            {
                (result, bool conditionBroken) =
                    result.ReformatBoundaries(
                        [result.OpenParenToken, result.Condition],
                        BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                (result, bool closerBroken) =
                    result.ReformatBoundaries(
                        [result.Condition, result.CloseParenToken],
                        BoundaryLayout.Structural(indentCount, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                widthChanged = conditionBroken || closerBroken;
            }

            return (
                result,
                joined
                || openerChanged
                || conditionChanged
                || closerJoined
                || closerChanged
                || statementChanged
                || elseChanged
                || widthChanged
            );
        }

        /// <summary>
        /// Joins a whitespace-only break between the condition and <c>)</c> with no separator.
        /// Protective trivia leaves the boundary unchanged; the condition interior is unchanged.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// if (a &amp;&amp; b
        /// )
        /// // After (Changed = true):
        /// if (a &amp;&amp; b)
        /// </code>
        /// <c>if (a &amp;&amp; b // keep</c> followed by <c>)</c> is unchanged.
        /// </example>
        private (IfStatementSyntax Node, bool Changed) JoinCloseParen(CancellationToken cancellationToken)
        {
            SyntaxToken last = node.Condition.GetLastToken();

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
        /// Identifies an inline <c>if (condition</c> header line whose width break would gain width: the condition
        /// shares the <c>(</c> line, <c>(</c> shares the <c>if</c> line, and the code before the condition is wider
        /// than one indentation level or the <c>if</c> does not lead its line.
        /// </summary>
        /// <example>With four-space indentation:
        /// <code>
        /// // if (a &amp;&amp; b)      → false; "if (" is a narrow left part
        /// // else if (a &amp;&amp; b) → true; the nested if does not lead its line
        /// // if (
        /// //     a &amp;&amp; b       → false; the condition already starts its own line
        /// </code></example>
        private bool CanBreakConditionForWidth(
            bool leading,
            FormattingOptions options,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken conditionStart = node.Condition.GetFirstToken();

            bool openerInline =
                node.IfKeyword.Span.ConnectsOnTheSameLineWith(
                    node.OpenParenToken.Span,
                    node.SyntaxTree,
                    cancellationToken
                );

            bool conditionInline =
                node.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                    conditionStart.Span,
                    node.SyntaxTree,
                    cancellationToken
                );

            return openerInline
                && conditionInline
                && !(leading && conditionStart.FollowsNarrowLeftPart(options, cancellationToken));
        }
    }
}
