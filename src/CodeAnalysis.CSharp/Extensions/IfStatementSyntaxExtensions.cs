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
        /// An authored break after <c>(</c> or before <c>)</c> separates both: the condition at baseline + 1 and
        /// <c>)</c> at baseline. A multiline condition puts <c>)</c> on its own line and also starts the condition on
        /// its own line, unless it already starts exactly one indentation level after a line-leading <c>if</c> (<c>if
        /// (</c> with <c>indent_size = 4</c>), so its continuation lines align with it. The leading query uses the
        /// walker's available context, so <c>else if</c> and <c>label: if</c> are not leading. Finally, an over-width
        /// header line breaks after <c>(</c> and before <c>)</c> unless the condition follows a narrow left part such
        /// as a line-leading <c>if (</c>.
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

            // A break inside the condition that its owner will join does not count.
            bool multilineCondition = node.Condition.WillBeMultiline(options, indentationWalker, cancellationToken);

            // An authored break before ')' keeps the parentheses separated, so a single-line condition starts its own
            // line too.
            bool closerBreakAuthored =
                !result.Condition.GetLastToken().Span.ConnectsOnTheSameLineWith(
                    result.CloseParenToken.Span,
                    result.SyntaxTree,
                    cancellationToken
                );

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
                && (
                    // A header part that will join its breaks is measured on its joined line.
                    node.Condition.WillJoinToOneLine(options, indentationWalker, cancellationToken)
                        ? indentationWalker.IsJoinedMaxLineLengthExceeded(
                            node,
                            result,
                            result.OpenParenToken,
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
                || elseChanged
                || widthChanged
            );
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

    extension(IfStatementSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this if statement's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// if  ( a )  { }  else { }
        /// // After:
        /// if (a) { } else { }
        /// ]]></code></example>
        internal (IfStatementSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this if statement's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.IfKeyword) => InlineSeparator.Space,
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ when left.Is(node.Condition) => InlineSeparator.None,
                _ when left.Is(node.CloseParenToken) => InlineSeparator.Space,
                _ when left.Is(node.Statement) => InlineSeparator.Space,
                _ => null
            };
    }
}
