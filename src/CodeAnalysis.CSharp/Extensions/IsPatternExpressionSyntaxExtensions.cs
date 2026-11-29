using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class IsPatternExpressionSyntaxExtensions
{
    /// <summary>A pattern whose single-line text is longer than this moves with <c>is</c> to its own line.</summary>
    private const uint PatternTextLimit = 50;

    extension(IsPatternExpressionSyntax node)
    {
        /// <summary>
        /// Places <c>is</c> as a leading part of its pattern at the expression baseline B. A whitespace-only
        /// <c>is</c>/pattern break joins with one space, whether <c>is</c> trails or leads. When
        /// <see cref="WillMoveIs"/> selects it, an inline <c>is</c> moves with the joined pattern to its own line at
        /// B + 1. A leading <c>is</c> stays at B + 1 without gaps. Protective trivia after <c>is</c> keeps the
        /// pattern on its own line at B + 1. Expression and pattern interiors stay with their owners.
        /// </summary>
        /// <example>At baseline 2 with default options:
        /// <code>
        /// // Before:
        ///         return person is {
        ///             Name: "A",
        ///             Age: &gt; 18
        ///         };
        /// // After:
        ///         return person
        ///             is {
        ///                 Name: "A",
        ///                 Age: &gt; 18
        ///             };
        /// // Before:
        ///         return o is
        ///
        ///         not null;
        /// // After:
        ///         return o is not null;
        /// </code></example>
        internal (IsPatternExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            SyntaxToken isKeyword = node.IsKeyword;
            SyntaxToken patternStart = node.Pattern.GetFirstToken();

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                isKeyword.JoinWhitespaceOnlyBoundary(
                    node.Pattern,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            IsPatternExpressionSyntax result = node;

            if (joined)
            {
                result =
                    node.ReplaceTokens(
                        [isKeyword, patternStart],
                        (original, _) =>
                            original == isKeyword
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    );
            }

            bool moveIs =
                !node.IsLeading(cancellationToken)
                && node.WillMoveIs(result, options, indentationWalker, cancellationToken);

            (result, bool isChanged) =
                result.ReformatBoundaries(
                    [result.Expression, result.IsKeyword],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: moveIs),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool patternChanged) =
                result.ReformatBoundaries(
                    [result.IsKeyword, result.Pattern],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (
                result,
                joined
                || isChanged
                || patternChanged
            );
        }

        /// <summary>
        /// Predicts whether this expression will be multiline after its own formatting: it spans lines now, or
        /// <see cref="WillMoveIs"/> moves <c>is</c>. Read-only.
        /// </summary>
        /// <example>
        /// <c>value is &gt; 0 and &lt; 10 or &gt; 100 and &lt; 200</c> returns true; <c>o is null</c> returns false.
        /// </example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || node.WillMoveIs(node, options, indentationWalker, cancellationToken);

        /// <summary>
        /// Decides whether an inline <c>is</c> moves with its pattern to its own line, measured on a candidate that
        /// already joins the <c>is</c>/pattern boundary: the pattern is or will be multiline, its text is longer
        /// than 50 characters, or the <c>is</c> line exceeds max width after a left part wider than one
        /// indentation level. There is no count condition.
        /// </summary>
        /// <example>With max_line_length = 40 at baseline 3:
        /// <code>
        /// return person is { Name: "Alice" };   // true: overlong after "return person"
        /// s is "abcdefghijklmnopqrstu";         // false at max 30: "s" is a narrow left part
        /// return value is &gt; 0 and &lt; 10 or &gt; 100 and &lt; 200;   // true: the pattern will chop
        /// </code></example>
        private bool WillMoveIs(
            IsPatternExpressionSyntax candidate,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            if (node.Pattern.WillBeMultiline(options, indentationWalker, cancellationToken))
            {
                // A pattern that only continues on deeper lines, or whose closer returns to the line's baseline,
                // needs no line of its own, so a narrow left part keeps it.
                if (!IsDelimited(node.Pattern)
                    && !node.Pattern.WillBeContinuationOnlyMultiline(options, indentationWalker, cancellationToken)
                )
                {
                    return true;
                }

                IsPatternExpressionSyntax placed =
                    (IsPatternExpressionSyntax)indentationWalker.GetInContext(node, candidate);

                return !placed.IsKeyword.FollowsNarrowLeftPart(options, cancellationToken);
            }

            // Breaks that stay are caught by the other triggers, so the range measures as joined.
            if (candidate.Pattern.GetFirstToken().IsJoinedSyntaxWidthExceeded(
                    candidate.Pattern.GetLastToken(),
                    PatternTextLimit,
                    options.IndentSize,
                    cancellationToken
                )
            )
            {
                return true;
            }

            if (!indentationWalker.IsMaxLineLengthExceeded(node, candidate, candidate.IsKeyword, options))
            {
                return false;
            }

            IsPatternExpressionSyntax contextual =
                (IsPatternExpressionSyntax)indentationWalker.GetInContext(node, candidate);

            return !contextual.IsKeyword.FollowsNarrowLeftPart(options, cancellationToken);
        }

        /// <summary>
        /// Tells whether a pattern is delimited, so its closer returns to the line where it starts: a property,
        /// positional or list pattern, or parentheses, also under <c>not</c>.
        /// </summary>
        /// <example><c>{ Name: "x" }</c>, <c>C(1, 2) c</c>, <c>[1, ..]</c>, <c>not (&gt; 0)</c>: true.
        /// <c>&gt; 0 and &lt; 10</c>, <c>string s</c>: false.</example>
        private static bool IsDelimited(PatternSyntax pattern) =>
            pattern switch
            {
                RecursivePatternSyntax or ListPatternSyntax or ParenthesizedPatternSyntax => true,
                UnaryPatternSyntax unary => IsDelimited(unary.Pattern),
                _ => false
            };

        /// <summary>Tests whether <c>is</c> starts its own line after the expression.</summary>
        /// <example><c>o is null</c> returns false; <c>o</c> above <c>is null</c> returns true.</example>
        private bool IsLeading(CancellationToken cancellationToken) =>
            !node.Expression.GetLastToken().Span.ConnectsOnTheSameLineWith(
                node.IsKeyword.Span,
                node.SyntaxTree,
                cancellationToken
            );
    }

    extension(IsPatternExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this is pattern expression's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// o  is  null
        /// // After:
        /// o is null
        /// ]]></code></example>
        internal (IsPatternExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this is pattern expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.IsKeyword) => InlineSeparator.Space,
                _ when left.Is(node.Expression) => InlineSeparator.Space,
                _ => null
            };
    }
}
