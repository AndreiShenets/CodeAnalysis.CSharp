using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class WhileStatementSyntaxExtensions
{
    extension(WhileStatementSyntax node)
    {
        /// <summary>
        /// Places the while statement's parentheses, condition start and embedded statement.
        /// Joins a whitespace-only <c>while</c>/<c>(</c> break with one space; protective trivia keeps <c>(</c>
        /// on its own line at the statement baseline + 1, where the parentheses then take their baseline.
        /// The body always starts its own line: a block at the
        /// statement baseline, any other statement, including an empty one, at baseline + 1.
        /// Removes blank lines at these boundaries; standalone comments use the following part's baseline.
        /// </summary>
        /// <remarks>
        /// An authored break after <c>(</c> or before <c>)</c> separates both, using baseline + 1 and baseline.
        /// A multiline condition puts <c>)</c> on its own line and also starts the condition on its own line,
        /// unless it already starts exactly one indentation level after a line-leading <c>while</c>, so its
        /// continuation lines align with it. Finally, an over-width header line breaks after <c>(</c> and
        /// before <c>)</c> unless the condition follows a narrow left part.
        /// The containing owner places the statement start; condition, block and nested statement interiors
        /// remain unchanged.
        /// </remarks>
        /// <example>With statement level 2 and default options:
        /// <code>
        /// // Before:
        ///         while
        ///             (a) continue;
        /// // After (Changed = true):
        ///         while (a)
        ///             continue;
        /// // Before:
        ///         while // keep
        ///             (a
        ///                 &amp;&amp; b) continue;
        /// // After (Changed = true; the condition interior is unchanged):
        ///         while // keep
        ///             (
        ///                 a
        ///                 &amp;&amp; b
        ///             )
        ///             continue;
        /// </code>
        /// </example>
        internal (WhileStatementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);
            bool leading = indentationWalker.IsLeading(node);

            (SyntaxTriviaList trailing, SyntaxTriviaList leadingTrivia, bool joined) =
                node.WhileKeyword.JoinWhitespaceOnlyBoundary(
                    node.OpenParenToken,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            WhileStatementSyntax result =
                joined
                    ? node.WithWhileKeyword(node.WhileKeyword.WithTrailingTrivia(trailing))
                        .WithOpenParenToken(node.OpenParenToken.WithLeadingTrivia(leadingTrivia))
                    : node;

            bool multilineCondition =
                node.Condition.WillBeMultiline(options, indentationWalker, cancellationToken);

            // A condition one level after a line-leading 'while' aligns with its continuation lines.
            bool conditionAligned =
                leading
                && result.Condition.GetFirstToken().StartsOneIndentLevelAfter(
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

            bool widthChanged = false;

            // Measured last: the body always starts its own line, so only the header line remains. A condition that
            // will join its breaks is measured on its joined line.
            if (result.CanBreakConditionForWidth(leading, options, cancellationToken)
                && (
                    node.Condition.WillJoinToOneLine(options, indentationWalker, cancellationToken)
                        ? indentationWalker.IsJoinedMaxLineLengthExceeded(
                            node,
                            result,
                            result.WhileKeyword,
                            result.CloseParenToken,
                            options
                        )
                        : indentationWalker.IsMaxLineLengthExceeded(node, result, options)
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
                joined
                || openerChanged
                || conditionChanged
                || closerChanged
                || statementChanged
                || widthChanged
            );
        }

        /// <summary>
        /// Identifies an inline <c>while (condition</c> header line whose width break would gain width: the
        /// condition shares the <c>(</c> line, <c>(</c> shares the <c>while</c> line, and the code before the
        /// condition is wider than one indentation level or the <c>while</c> does not lead its line.
        /// </summary>
        /// <example>With four-space indentation:
        /// <code>
        /// // while (a &amp;&amp; b)  → true; "while (" is wider than one level
        /// // while (
        /// //     a &amp;&amp; b      → false; the condition already starts its own line
        /// </code></example>
        private bool CanBreakConditionForWidth(
            bool leading,
            FormattingOptions options,
            CancellationToken cancellationToken
        )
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
                && !(leading && conditionStart.FollowsNarrowLeftPart(options, cancellationToken));
        }
    }

    extension(WhileStatementSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this while statement's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// while  ( a )  ;
        /// // After:
        /// while (a) ;
        /// ]]></code></example>
        internal (WhileStatementSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this while statement's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.WhileKeyword) => InlineSeparator.Space,
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ when left.Is(node.Condition) => InlineSeparator.None,
                _ when left.Is(node.CloseParenToken) => InlineSeparator.Space,
                _ => null
            };
    }
}
