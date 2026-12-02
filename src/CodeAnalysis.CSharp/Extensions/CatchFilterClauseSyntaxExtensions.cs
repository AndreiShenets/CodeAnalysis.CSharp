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
        /// baseline + 1, where the parentheses then take their baseline. Removes blank lines at these boundaries.
        /// </summary>
        /// <remarks>
        /// Authored breaks after <c>(</c> are preserved at the parentheses baseline + 1 and put <c>)</c> on its own
        /// line at that baseline. A multiline expression or a break before <c>)</c> also starts the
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

            bool multilineExpression = node.FilterExpression.WillBeMultiline(options, indentationWalker, cancellationToken);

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

            // An authored break before ')' keeps the parentheses separated.
            bool closerKeptApart =
                !result.FilterExpression.GetLastToken().Span.ConnectsOnTheSameLineWith(
                    result.CloseParenToken.Span,
                    result.SyntaxTree,
                    cancellationToken
                );

            // An expression one level after a line-leading 'when' aligns with its continuation lines, unless an
            // authored break keeps ')' apart and expands the parentheses.
            bool expressionAligned =
                leading
                && !closerKeptApart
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
                && (
                    // A header part that will join its breaks is measured on its joined line.
                    node.FilterExpression.WillJoinToOneLine(options, indentationWalker, cancellationToken)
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
                || expressionChanged
                || closerChanged
                || widthChanged
            );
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

    extension(CatchFilterClauseSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this catch filter clause's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// when  ( a )
        /// // After:
        /// when (a)
        /// ]]></code></example>
        internal (CatchFilterClauseSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this catch filter clause's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.WhenKeyword) => InlineSeparator.Space,
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ when left.Is(node.FilterExpression) => InlineSeparator.None,
                _ => null
            };
    }
}
