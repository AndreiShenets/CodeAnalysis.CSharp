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
        /// on its own line at the statement baseline. The body and else always start their own lines:
        /// a block and <c>else</c> at the statement baseline, any other statement at baseline + 1.
        /// Removes blank lines at these boundaries; standalone comments use the following part's baseline.
        /// </summary>
        /// <remarks>
        /// Authored breaks after <c>(</c> and before <c>)</c> are preserved, using baseline + 1 and baseline.
        /// A multiline condition puts <c>)</c> on its own line and also starts the condition on its own line,
        /// unless it already starts exactly one indentation level after a line-leading <c>if</c>
        /// (<c>if (</c> with <c>indent_size = 4</c>), so its continuation lines align with it. The leading query
        /// uses the walker's available context, so <c>else if</c> and <c>label: if</c> are not leading.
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
        ///             &amp;&amp; b) return;
        /// // After (Changed = true; the condition interior is unchanged):
        ///         if // keep
        ///         (
        ///             a
        ///             &amp;&amp; b
        ///         )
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

            bool multilineCondition = result.Condition.HasMultilineSpan(cancellationToken);

            // A condition one level after a line-leading 'if' aligns with its continuation lines.
            bool conditionAligned =
                leading
                && result.Condition.GetFirstToken().StartsOneIndentLevelAfter(
                    result.IfKeyword,
                    options,
                    cancellationToken
                );

            (result, bool openerChanged) =
                result.ReformatBoundaries(
                    [result.IfKeyword, result.OpenParenToken],
                    BoundaryLayout.Structural(indentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool conditionChanged) =
                result.ReformatBoundaries(
                    [result.OpenParenToken, result.Condition],
                    BoundaryLayout.Structural(
                        indentCount + 1,
                        breakRequired: multilineCondition && !conditionAligned
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool closerChanged) =
                result.ReformatBoundaries(
                    [result.Condition, result.CloseParenToken],
                    BoundaryLayout.Structural(indentCount, breakRequired: multilineCondition),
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

            return (
                result,
                joined
                || openerChanged
                || conditionChanged
                || closerChanged
                || statementChanged
                || elseChanged
            );
        }
    }
}
