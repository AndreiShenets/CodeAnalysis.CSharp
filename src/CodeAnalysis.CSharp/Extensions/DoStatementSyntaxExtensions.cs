using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class DoStatementSyntaxExtensions
{
    extension(DoStatementSyntax node)
    {
        /// <summary>
        /// Places the do statement's embedded statement, trailing <c>while</c>, parentheses, condition start and
        /// terminator. The body always starts its own line: a block at the statement baseline, any other
        /// statement, including an empty one, at baseline + 1. The trailing <c>while</c> always starts its own
        /// line at the statement baseline. Joins a whitespace-only <c>while</c>/<c>(</c> break with one space and
        /// a whitespace-only <c>)</c>/<c>;</c> break with none; protective trivia keeps <c>(</c> on its own
        /// line at the statement baseline + 1, where the parentheses then take their baseline, and <c>;</c> on its
        /// own line at the statement baseline. Removes blank lines at these boundaries; standalone comments
        /// use the following part's baseline.
        /// </summary>
        /// <remarks>
        /// An authored break after <c>(</c> or before <c>)</c> separates both, using baseline + 1 and baseline.
        /// A multiline condition puts <c>)</c> on its own line and also starts the condition on its own line,
        /// unless it already starts exactly one indentation level after <c>while</c>, so its continuation lines
        /// align with it. Finally, an over-width <c>while</c> line breaks after <c>(</c> and before <c>)</c>
        /// unless the condition follows a narrow left part.
        /// The containing owner places the statement start; condition, block and nested statement interiors
        /// remain unchanged.
        /// </remarks>
        /// <example>With statement level 2 and default options:
        /// <code>
        /// // Before:
        ///         do { } while
        ///             (a)
        ///                 ;
        /// // After (Changed = true):
        ///         do
        ///         { }
        ///         while (a);
        /// // Before:
        ///         do continue; while // keep
        ///             (a
        ///                 &amp;&amp; b) // keep
        ///                 ;
        /// // After (Changed = true; the condition interior is unchanged):
        ///         do
        ///             continue;
        ///         while // keep
        ///             (
        ///                 a
        ///                 &amp;&amp; b
        ///             ) // keep
        ///         ;
        /// </code>
        /// </example>
        internal (DoStatementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            uint statementIndentCount =
                node.Statement is BlockSyntax
                    ? indentCount
                    : indentCount + 1;

            (DoStatementSyntax result, bool statementChanged) =
                node.ReformatBoundaries(
                    [node.DoKeyword, node.Statement],
                    BoundaryLayout.Structural(statementIndentCount, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool whileChanged) =
                result.ReformatBoundaries(
                    [result.Statement, result.WhileKeyword],
                    BoundaryLayout.Structural(indentCount, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

            (SyntaxTriviaList trailing, SyntaxTriviaList leadingTrivia, bool joined) =
                result.WhileKeyword.JoinWhitespaceOnlyBoundary(
                    result.OpenParenToken,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            if (joined)
            {
                result =
                    result.WithWhileKeyword(result.WhileKeyword.WithTrailingTrivia(trailing))
                        .WithOpenParenToken(result.OpenParenToken.WithLeadingTrivia(leadingTrivia));
            }

            bool multilineCondition =
                node.Condition.WillBeMultiline(options, indentationWalker, cancellationToken);

            // A condition one level after the line-leading 'while' aligns with its continuation lines.
            bool conditionAligned =
                result.Condition.GetFirstToken().StartsOneIndentLevelAfter(
                    result.WhileKeyword,
                    options,
                    cancellationToken
                );

            // Protective trivia keeps '(' below the keyword, moving the parentheses one level in.
            uint parenIndentCount =
                result.WhileKeyword.Span.ConnectsOnTheSameLineWith(
                    result.OpenParenToken.Span,
                    result.SyntaxTree,
                    cancellationToken
                )
                    ? indentCount
                    : indentCount + 1;

            (result, bool openerChanged) =
                result.ReformatBoundaries(
                    [result.WhileKeyword, result.OpenParenToken],
                    BoundaryLayout.Structural(parenIndentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            // An authored break before ')' keeps the parentheses separated, so a single-line condition starts its own
            // line too.
            bool closerBreakAuthored =
                !result.Condition.GetLastToken().Span.ConnectsOnTheSameLineWith(
                    result.CloseParenToken.Span,
                    result.SyntaxTree,
                    cancellationToken
                );

            (result, bool conditionChanged) =
                result.ReformatBoundaries(
                    [result.OpenParenToken, result.Condition],
                    BoundaryLayout.Structural(
                        parenIndentCount + 1,
                        breakRequired:
                            multilineCondition
                                ? !conditionAligned
                                : closerBreakAuthored
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            // A separated ')' balances a separated condition.
            bool closerSeparated =
                multilineCondition
                || closerBreakAuthored
                || !result.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                    result.Condition.GetFirstToken().Span,
                    result.SyntaxTree,
                    cancellationToken
                );

            (result, bool closerChanged) =
                result.ReformatBoundaries(
                    [result.Condition, result.CloseParenToken],
                    BoundaryLayout.Structural(parenIndentCount, breakRequired: closerSeparated),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool terminatorJoined) =
                result.JoinTokenBoundary(result.CloseParenToken, result.SemicolonToken, cancellationToken);

            (result, bool terminatorChanged) =
                result.ReformatBoundaries(
                    [result.CloseParenToken, result.SemicolonToken],
                    BoundaryLayout.Structural(indentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            bool widthChanged = false;

            // Measured last: the body and 'while' always start their own lines, so only the 'while' line remains.
            if (result.CanBreakConditionForWidth(options, cancellationToken)
                && (
                    // A condition that will join its breaks is measured on its joined line.
                    node.Condition.WillJoinToOneLine(options, indentationWalker, cancellationToken)
                        ? result.IsJoinedMaxLineLengthExceeded(
                            options,
                            result.WhileKeyword,
                            result.SemicolonToken,
                            cancellationToken
                        )
                        : result.IsMaxLineLengthExceeded(options, result.WhileKeyword, cancellationToken)
                )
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
                statementChanged
                || whileChanged
                || joined
                || openerChanged
                || conditionChanged
                || closerChanged
                || terminatorJoined
                || terminatorChanged
                || widthChanged
            );
        }

        /// <summary>
        /// Joins a whitespace-only break between two adjacent tokens of this statement with no separator.
        /// Protective trivia leaves the boundary unchanged; the condition interior is unchanged.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// while (a &amp;&amp; b
        /// )
        ///     ;
        /// // After joining the condition and ')', then ')' and ';' (Changed = true each):
        /// while (a &amp;&amp; b);
        /// </code>
        /// <c>while (a) // keep</c> followed by <c>;</c> on the next line is unchanged.
        /// </example>
        private (DoStatementSyntax Node, bool Changed) JoinTokenBoundary(
            SyntaxToken first,
            SyntaxToken second,
            CancellationToken cancellationToken
        )
        {
            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                first.JoinWhitespaceOnlyBoundary(second, default, cancellationToken);

            return joined
                ? (
                    node.ReplaceTokens(
                        [first, second],
                        (original, _) =>
                            original == first
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    ),
                    true
                )
                : (node, false);
        }

        /// <summary>
        /// Identifies an inline <c>while (condition</c> line whose width break would gain width: the condition
        /// shares the <c>(</c> line, <c>(</c> shares the <c>while</c> line, and the code before the condition is
        /// wider than one indentation level.
        /// </summary>
        /// <example>With four-space indentation:
        /// <code>
        /// // while (a &amp;&amp; b); → true; "while (" is wider than one level
        /// // while (
        /// //     a &amp;&amp; b        → false; the condition already starts its own line
        /// </code></example>
        private bool CanBreakConditionForWidth(FormattingOptions options, CancellationToken cancellationToken)
        {
            SyntaxToken conditionStart = node.Condition.GetFirstToken();

            bool openerInline =
                node.WhileKeyword.Span.ConnectsOnTheSameLineWith(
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
                && !conditionStart.FollowsNarrowLeftPart(options, cancellationToken);
        }
    }

    extension(DoStatementSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this do statement's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// do ;  while  ( a ) ;
        /// // After:
        /// do; while (a);
        /// ]]></code></example>
        internal (DoStatementSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this do statement's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                // do; takes no space before an empty statement.
                _ when left.Is(node.DoKeyword) && right.IsKind(SyntaxKind.EmptyStatement) =>
                    InlineSeparator.None,
                _ when left.Is(node.DoKeyword) => InlineSeparator.Space,
                _ when left.Is(node.WhileKeyword) => InlineSeparator.Space,
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ when left.Is(node.Condition) => InlineSeparator.None,
                _ when left.Is(node.CloseParenToken) => InlineSeparator.None,
                _ when left.Is(node.Statement) => InlineSeparator.Space,
                _ => null
            };
    }
}
