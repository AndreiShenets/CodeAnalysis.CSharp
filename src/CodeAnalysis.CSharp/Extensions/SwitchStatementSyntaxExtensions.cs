using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SwitchStatementSyntaxExtensions
{
    extension(SwitchStatementSyntax node)
    {
        /// <summary>
        /// Places the switch header, braces and whole direct sections. Joins a whitespace-only break after
        /// <c>switch</c> with one space; the body always starts below the header at the statement baseline;
        /// sections start their own lines at baseline + 1, with a blank line between two sections when either
        /// is multiline. An over-width <c>(</c> line finally breaks after <c>(</c> and before <c>)</c> unless
        /// the expression follows a narrow left part.
        /// </summary>
        /// <remarks>
        /// The containing owner places the statement start. Governing-expression, section, label and statement
        /// interiors remain unchanged for their own owners.
        /// </remarks>
        /// <example>With statement level 2 and default options:
        /// <code>
        /// // Before:
        ///         switch
        ///         (value) { case 1: break; default: return; }
        /// // After (Changed = true):
        ///         switch (value)
        ///         {
        ///             case 1: break;
        ///             default: return;
        ///         }
        /// </code>
        /// <c>switch (value)</c> followed by an already separated empty <c>{ }</c> is unchanged.
        /// </example>
        internal (SwitchStatementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);
            bool leading = indentationWalker.IsLeading(node);

            // Predicted on the original node, the walker's cache key, so a rewritten copy needs no context.
            bool expressionWillBeMultiline =
                node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken);

            (SwitchStatementSyntax result, bool headerChanged) =
                node.ReformatHeader(
                    options,
                    indentCount,
                    expressionWillBeMultiline,
                    leading,
                    newLine,
                    forWidth: false,
                    cancellationToken
                );

            (result, bool bodyChanged) =
                result.ReformatBody(options, indentCount, newLine, cancellationToken);

            bool widthChanged = false;

            // Measured last: the body always starts below the header, so only the header line remains.
            if (result.CanBreakExpressionForWidth(leading, options, cancellationToken)
                && indentationWalker.IsMaxLineLengthExceeded(node, result, options)
            )
            {
                (result, widthChanged) =
                    result.ReformatHeader(
                        options,
                        indentCount,
                        expressionWillBeMultiline,
                        leading,
                        newLine,
                        forWidth: true,
                        cancellationToken
                    );
            }

            return (result, headerChanged || bodyChanged || widthChanged);
        }

        /// <summary>
        /// Identifies an inline <c>switch (expression</c> header line whose width break would gain width: the
        /// expression shares the <c>(</c> line, <c>(</c> shares the <c>switch</c> line, and the code before the
        /// expression is wider than one indentation level or the switch does not lead its line.
        /// A tuple expression owns its parentheses, so there is no such break.
        /// </summary>
        /// <example>With four-space indentation:
        /// <code>
        /// // switch (value + value)  → true; "switch (" is wider than four columns
        /// // switch (value, value)   → false; no switch-owned parentheses
        /// // switch (
        /// //     value + value       → false; the expression already starts its own line
        /// </code></example>
        private bool CanBreakExpressionForWidth(
            bool leading,
            FormattingOptions options,
            CancellationToken cancellationToken
        )
        {
            if (node.OpenParenToken.RawKind == 0)
            {
                return false;
            }

            SyntaxToken expressionStart = node.Expression.GetFirstToken();

            bool openerInline =
                node.SwitchKeyword.Span.ConnectsOnTheSameLineWith(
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

        /// <summary>
        /// Places the header parts from <c>switch</c> through the opening brace.
        /// With parentheses: a whitespace-only <c>switch</c>/<c>(</c> break joins with one space and protective
        /// trivia keeps <c>(</c> at the statement baseline + 1, where the parentheses then take their baseline;
        /// a separated expression uses the parentheses baseline + 1 and a separated <c>)</c> that baseline. A multiline expression puts <c>)</c> on its own line and also starts below
        /// <c>(</c> unless it starts exactly one indentation level after a line-leading <c>switch</c>.
        /// <paramref name="forWidth"/> requests both breaks. A tuple expression owns its parentheses: it joins
        /// <c>switch</c>, or moves intact to baseline + 1 when multiline.
        /// </summary>
        /// <example>With statement level 2 and default options:
        /// <code>
        /// // Before:
        ///         switch (first
        ///             &amp;&amp; second) { }
        /// // After (Changed = true; the expression interior is unchanged):
        ///         switch (
        ///             first
        ///             &amp;&amp; second
        ///         )
        ///         { }
        /// // Before:
        ///         switch (value,
        ///                 value) { }
        /// // After (Changed = true):
        ///         switch
        ///             (value,
        ///                 value)
        ///         { }
        /// </code>
        /// </example>
        private (SwitchStatementSyntax Node, bool Changed) ReformatHeader(
            FormattingOptions options,
            uint indentCount,
            bool expressionWillBeMultiline,
            bool leading,
            SyntaxTrivia newLine,
            bool forWidth,
            CancellationToken cancellationToken
        )
        {
            bool hasParens = node.OpenParenToken.RawKind != 0;
            bool multilineExpression = node.Expression.HasMultilineSpan(cancellationToken) || expressionWillBeMultiline;
            SyntaxNodeOrToken afterKeyword = hasParens ? node.OpenParenToken : node.Expression;

            (SwitchStatementSyntax result, bool joined) =
                hasParens || !multilineExpression
                    ? node.JoinAfterKeyword(afterKeyword, cancellationToken)
                    : (node, false);

            if (!hasParens)
            {
                (result, bool tupleChanged) =
                    result.ReformatBoundaries(
                        [result.SwitchKeyword, result.Expression],
                        BoundaryLayout.Structural(
                            multilineExpression ? indentCount + 1 : indentCount,
                            breakRequired: multilineExpression
                        ),
                        options,
                        newLine,
                        cancellationToken
                    );

                return (result, joined || tupleChanged);
            }

            // Protective trivia keeps '(' below the keyword, moving the parentheses one level in.
            uint parenIndentCount =
                result.SwitchKeyword.Span.ConnectsOnTheSameLineWith(
                    result.OpenParenToken.Span,
                    result.SyntaxTree,
                    cancellationToken
                )
                    ? indentCount
                    : indentCount + 1;

            (result, bool openerChanged) =
                result.ReformatBoundaries(
                    [result.SwitchKeyword, result.OpenParenToken],
                    BoundaryLayout.Structural(parenIndentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            bool expressionAligned =
                leading
                && result.Expression.GetFirstToken().StartsOneIndentLevelAfter(
                    result.SwitchKeyword,
                    options,
                    cancellationToken
                );

            (result, bool expressionChanged) =
                result.ReformatBoundaries(
                    [result.OpenParenToken, result.Expression],
                    BoundaryLayout.Structural(
                        parenIndentCount + 1,
                        breakRequired:
                            forWidth
                            || (multilineExpression && !expressionAligned)
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            // A separated ')' balances a separated expression; otherwise a whitespace-only break joins back.
            bool closerSeparated =
                forWidth
                || multilineExpression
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

            return (
                result,
                joined
                || openerChanged
                || expressionChanged
                || closerJoined
                || closerChanged
            );
        }

        /// <summary>
        /// Joins a whitespace-only break between the governing expression and <c>)</c> with no separator.
        /// Protective trivia leaves the boundary unchanged; the expression interior is unchanged.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// switch (value
        /// )
        /// // After (Changed = true):
        /// switch (value)
        /// </code>
        /// <c>switch (value // keep</c> followed by <c>)</c> is unchanged.
        /// </example>
        private (SwitchStatementSyntax Node, bool Changed) JoinCloseParen(CancellationToken cancellationToken)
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
        /// Joins a whitespace-only break between <c>switch</c> and the following header part with one space.
        /// Protective trivia leaves the boundary unchanged.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// switch
        ///     (value)
        /// // After (Changed = true):
        /// switch (value)
        /// </code>
        /// <c>switch // keep</c> followed by <c>(value)</c> is unchanged.
        /// </example>
        private (SwitchStatementSyntax Node, bool Changed) JoinAfterKeyword(
            SyntaxNodeOrToken following,
            CancellationToken cancellationToken
        )
        {
            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                node.SwitchKeyword.JoinWhitespaceOnlyBoundary(
                    following,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            if (!joined)
            {
                return (node, false);
            }

            SyntaxToken first =
                following.IsNode
                    ? following.AsNode()!.GetFirstToken()
                    : following.AsToken();

            SwitchStatementSyntax result =
                node.ReplaceTokens(
                    [node.SwitchKeyword, first],
                    (original, _) =>
                        original == node.SwitchKeyword
                            ? original.WithTrailingTrivia(trailing)
                            : original.WithLeadingTrivia(leading)
                );

            return (result, true);
        }

        /// <summary>
        /// Places the opening brace below the header, each whole section on its own line at baseline + 1, and
        /// the closing brace at the baseline. Adds a blank line between adjacent sections when either is
        /// multiline and removes brace-edge gaps; larger authored gaps between sections are preserved.
        /// A compact empty body moves intact; a multiline empty body keeps separate braces.
        /// </summary>
        /// <example>With statement level 2 and default options:
        /// <code>
        /// // Before:
        ///         switch (value) {
        ///             case 1:
        ///                 break;
        ///             default: break; }
        /// // After (Changed = true; section interiors are unchanged):
        ///         switch (value)
        ///         {
        ///             case 1:
        ///                 break;
        ///
        ///             default: break;
        ///         }
        /// </code>
        /// </example>
        private (SwitchStatementSyntax Node, bool Changed) ReformatBody(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxNodeOrToken headerEnd =
                node.CloseParenToken.RawKind != 0
                    ? node.CloseParenToken
                    : node.Expression;

            (SwitchStatementSyntax result, bool openerChanged) =
                node.ReformatBoundaries(
                    [headerEnd, node.OpenBraceToken],
                    BoundaryLayout.Structural(indentCount, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

            if (result.Sections.Count == 0)
            {
                bool bodyMultiline =
                    TextSpan.FromBounds(result.OpenBraceToken.SpanStart, result.CloseBraceToken.Span.End)
                        .IsMultiline(result.SyntaxTree, cancellationToken);

                (result, bool emptyChanged) =
                    result.ReformatBoundaries(
                        [result.OpenBraceToken, result.CloseBraceToken],
                        BoundaryLayout.EmptyBlock(indentCount, indentCount + 1, breakRequired: bodyMultiline),
                        options,
                        newLine,
                        cancellationToken
                    );

                return (result, openerChanged || emptyChanged);
            }

            (result, bool firstChanged) =
                result.ReformatBoundaries(
                    [result.OpenBraceToken, result.Sections[0]],
                    BoundaryLayout.BlockStart(indentCount + 1),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool sectionsChanged) =
                result.ReformatBoundaries(
                    result.Sections,
                    BoundaryLayout.BetweenStatements(indentCount + 1),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool gapsChanged) =
                result.ReformatSectionGaps(result.Sections, newLine, cancellationToken);

            (result, bool closerChanged) =
                result.ReformatBoundaries(
                    [result.Sections.Last().GetLastToken(), result.CloseBraceToken],
                    BoundaryLayout.BlockEnd(indentCount, indentCount + 1),
                    options,
                    newLine,
                    cancellationToken
                );

            return (
                result,
                openerChanged
                || firstChanged
                || sectionsChanged
                || gapsChanged
                || closerChanged
            );
        }
    }
}
