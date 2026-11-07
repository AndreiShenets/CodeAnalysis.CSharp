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
        /// is multiline. An over-width <c>(</c> line finally breaks after <c>(</c> and before <c>)</c>.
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

            (SwitchStatementSyntax result, bool headerChanged) =
                node.ReformatHeader(options, indentCount, leading, newLine, cancellationToken, forWidth: false);

            (result, bool bodyChanged) =
                result.ReformatBody(options, indentCount, newLine, cancellationToken);

            bool widthChanged = false;

            if (result.OpenParenToken.RawKind != 0
                && result.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                    result.Expression.GetFirstToken().Span,
                    result.SyntaxTree,
                    cancellationToken
                )
                && result.IsMaxLineLengthExceeded(options, result.OpenParenToken, cancellationToken)
            )
            {
                (result, widthChanged) =
                    result.ReformatHeader(options, indentCount, leading, newLine, cancellationToken, forWidth: true);
            }

            return (result, headerChanged || bodyChanged || widthChanged);
        }

        /// <summary>
        /// Places the header parts from <c>switch</c> through the opening brace.
        /// With parentheses: a whitespace-only <c>switch</c>/<c>(</c> break joins with one space and protective
        /// trivia keeps <c>(</c> at the statement baseline; a separated expression uses baseline + 1 and a separated
        /// <c>)</c> the baseline. A multiline expression puts <c>)</c> on its own line and also starts below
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
            bool leading,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken,
            bool forWidth
        )
        {
            bool hasParens = node.OpenParenToken.RawKind != 0;
            bool multilineExpression = node.Expression.HasMultilineSpan(cancellationToken);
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

            (result, bool openerChanged) =
                result.ReformatBoundaries(
                    [result.SwitchKeyword, result.OpenParenToken],
                    BoundaryLayout.Structural(indentCount, breakRequired: false),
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
                        indentCount + 1,
                        breakRequired:
                            forWidth
                            || (multilineExpression && !expressionAligned)
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool closerChanged) =
                result.ReformatBoundaries(
                    [result.Expression, result.CloseParenToken],
                    BoundaryLayout.Structural(indentCount, breakRequired: forWidth || multilineExpression),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, joined || openerChanged || expressionChanged || closerChanged);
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
