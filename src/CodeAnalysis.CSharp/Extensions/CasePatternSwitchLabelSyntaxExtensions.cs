using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class CasePatternSwitchLabelSyntaxExtensions
{
    extension(CasePatternSwitchLabelSyntax node)
    {
        /// <summary>
        /// Places the pattern, when clause and colon like control-flow parentheses, with <c>case</c> as the
        /// opener and the part before <c>:</c> as the closed header. A separated pattern uses the label
        /// baseline + 1; a multiline or predicted-multiline pattern always starts below <c>case</c>. The when clause
        /// starts its own line at the label baseline when the pattern is separated, when the clause is multiline, or
        /// finally when its inline line exceeds the maximum width. <c>:</c> starts its own line at the label baseline
        /// after a multiline when clause, or after a separated pattern without one; otherwise a whitespace-only
        /// break before <c>:</c> joins back. Inline spacing and protective trivia are preserved; gaps are removed.
        /// </summary>
        /// <remarks>
        /// The containing section places the label start. Pattern and when-clause interiors remain unchanged for
        /// their own owners. <c>case</c> is never wider than one indentation level, so moving the pattern gains
        /// no width; only the when clause moves for width.
        /// </remarks>
        /// <example>With label level 3 and default options:
        /// <code>
        /// // Before:
        ///             case > 0
        ///                 and &lt; 99 when value &gt; 9:
        /// // After (Changed = true; the pattern interior is unchanged):
        ///             case
        ///                 &gt; 0
        ///                 and &lt; 99
        ///             when value &gt; 9:
        /// // Before:
        ///             case int x when
        ///                 x &gt; 9:
        /// // After (Changed = true; the when-clause interior is unchanged):
        ///             case int x
        ///             when
        ///                 x &gt; 9
        ///             :
        /// </code>
        /// With max_line_length = 43, <c>case int x when x &gt; 9 &amp;&amp; x &lt; 99:</c> at level 3 moves
        /// <c>when x &gt; 9 &amp;&amp; x &lt; 99:</c> to its own line at level 3.
        /// <c>case   int a  when a &gt; 99  :</c> is unchanged.
        /// </example>
        internal (CasePatternSwitchLabelSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            // Predicted on the original node, the walker's cache key, so a rewritten copy needs no context.
            bool patternWillBeMultiline = node.Pattern.WillBeMultiline(options, indentationWalker, cancellationToken);

            bool whenWillBeMultiline =
                node.WhenClause is { } predicted
                && predicted.WillBeMultiline(options, indentationWalker, cancellationToken);

            (CasePatternSwitchLabelSyntax result, bool changed) =
                node.ReformatParts(
                    options,
                    indentCount,
                    patternWillBeMultiline,
                    whenWillBeMultiline,
                    newLine,
                    forWidth: false,
                    cancellationToken
                );

            if (result.WhenClause is { } whenClause
                && result.Pattern.GetLastToken().Span.ConnectsOnTheSameLineWith(
                    whenClause.WhenKeyword.Span,
                    result.SyntaxTree,
                    cancellationToken
                )
                && indentationWalker.IsMaxLineLengthExceeded(node, result, whenClause.WhenKeyword, options)
            )
            {
                (result, bool widthChanged) =
                    result.ReformatParts(
                        options,
                        indentCount,
                        patternWillBeMultiline,
                        whenWillBeMultiline,
                        newLine,
                        forWidth: true,
                        cancellationToken
                    );

                changed |= widthChanged;
            }

            return (result, changed);
        }

        /// <summary>
        /// Places the pattern, optional when clause and colon at the label-relative levels described by
        /// <see cref="ReformatLayout"/>. <paramref name="forWidth"/> requests the when-clause break.
        /// </summary>
        /// <example>With label level 3, default options and <paramref name="forWidth"/> = true:
        /// <code>
        /// // Before:
        ///             case int x when x &gt; 9:
        /// // After (Changed = true):
        ///             case int x
        ///             when x &gt; 9:
        /// </code>
        /// With <paramref name="forWidth"/> = false the same label is unchanged.
        /// </example>
        private (CasePatternSwitchLabelSyntax Node, bool Changed) ReformatParts(
            FormattingOptions options,
            uint indentCount,
            bool patternWillBeMultiline,
            bool whenWillBeMultiline,
            SyntaxTrivia newLine,
            bool forWidth,
            CancellationToken cancellationToken
        )
        {
            bool multilinePattern = patternWillBeMultiline || node.Pattern.HasMultilineSpan(cancellationToken);

            bool patternSeparated =
                multilinePattern
                || !node.Keyword.Span.ConnectsOnTheSameLineWith(
                    node.Pattern.GetFirstToken().Span,
                    node.SyntaxTree,
                    cancellationToken
                );

            (CasePatternSwitchLabelSyntax result, bool patternChanged) =
                node.ReformatBoundaries(
                    [node.Keyword, node.Pattern],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: multilinePattern),
                    options,
                    newLine,
                    cancellationToken
                );

            bool whenChanged = false;
            bool colonSeparated = patternSeparated;

            if (result.WhenClause is { } whenClause)
            {
                bool multilineWhen = whenWillBeMultiline || whenClause.HasMultilineSpan(cancellationToken);

                (result, whenChanged) =
                    result.ReformatBoundaries(
                        [result.Pattern, whenClause],
                        BoundaryLayout.Structural(
                            indentCount,
                            breakRequired:
                                forWidth
                                || patternSeparated
                                || multilineWhen
                        ),
                        options,
                        newLine,
                        cancellationToken
                    );

                colonSeparated = multilineWhen;
            }

            (result, bool colonJoined) =
                colonSeparated
                    ? (result, false)
                    : result.JoinColon(result.GetPartBeforeColon().GetLastToken(), cancellationToken);

            (result, bool colonChanged) =
                result.ReformatBoundaries(
                    [result.GetPartBeforeColon(), result.ColonToken],
                    BoundaryLayout.Structural(indentCount, breakRequired: colonSeparated),
                    options,
                    newLine,
                    cancellationToken
                );

            return (
                result,
                patternChanged
                || whenChanged
                || colonJoined
                || colonChanged
            );
        }

        /// <summary>Returns the direct part that precedes <c>:</c>: the when clause if present, else the pattern.</summary>
        /// <example>
        /// <code>
        /// // case int x when x &gt; 0:  → when x &gt; 0
        /// // case int x:              → int x
        /// </code>
        /// </example>
        private SyntaxNode GetPartBeforeColon() =>
            node.WhenClause is { } whenClause
                ? whenClause
                : node.Pattern;

        /// <summary>
        /// Joins a whitespace-only break between <paramref name="last"/>, the final token before <c>:</c>, and
        /// <c>:</c> with no separator. Protective trivia leaves the boundary unchanged; child interiors are
        /// unchanged.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// case int x when x &gt; 0
        /// :
        /// // After (Changed = true):
        /// case int x when x &gt; 0:
        /// </code>
        /// <c>case int x // keep</c> followed by <c>:</c> is unchanged.
        /// </example>
        private (CasePatternSwitchLabelSyntax Node, bool Changed) JoinColon(
            SyntaxToken last,
            CancellationToken cancellationToken
        )
        {
            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                last.JoinWhitespaceOnlyBoundary(node.ColonToken, default, cancellationToken);

            return joined
                ? (
                    node.ReplaceTokens(
                        [last, node.ColonToken],
                        (original, _) =>
                            original == last
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    ),
                    true
                )
                : (node, false);
        }
    }

    extension(CasePatternSwitchLabelSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this case pattern switch label's own parts to the separators of Roslyn's
        /// default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// case  int a  when a > 99 :
        /// // After:
        /// case int a when a > 99:
        /// ]]></code></example>
        internal (CasePatternSwitchLabelSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this case pattern switch label's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Keyword) => InlineSeparator.Space,
                _ when left.Is(node.WhenClause) => InlineSeparator.None,
                _ when right.Is(node.WhenClause) => InlineSeparator.Space,
                _ when right.Is(node.ColonToken) => InlineSeparator.None,
                _ => null
            };
    }
}
