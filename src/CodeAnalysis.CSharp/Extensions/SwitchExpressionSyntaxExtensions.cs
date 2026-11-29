using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SwitchExpressionSyntaxExtensions
{
    extension(SwitchExpressionSyntax node)
    {
        /// <summary>
        /// Formats the <c>switch</c> keyword, braces, arm starts and commas at the expression baseline B. A nonempty
        /// body always chops: <c>{</c> and <c>}</c> start their own lines at B and each arm at B + 1. Whitespace-only
        /// breaks before commas join; a trailing comma is kept. A blank line separates a multiline arm from its
        /// neighbors; other authored gaps between arms are preserved, brace-edge gaps removed. After a governing
        /// expression that will be multiline, <c>switch</c> and <c>{</c> start their own lines at B + 1. A
        /// <c>switch</c> separated from a single-line governing expression also stays on its own line at B + 1. In
        /// both cases the braces and arms follow it one level in, as <c>with</c> does; a separated empty body loses
        /// its gaps. An empty body otherwise keeps its shape. Governing-expression and arm interiors stay with their
        /// owners.
        /// </summary>
        /// <example>At baseline 2:
        /// <code>
        /// // Before:
        ///         x switch { 1 =&gt; "a", _ =&gt; "b" }
        /// // After:
        ///         x switch
        ///         {
        ///             1 =&gt; "a",
        ///             _ =&gt; "b"
        ///         }
        /// // Before:
        ///         x
        ///             switch
        ///         {
        ///
        ///         }
        /// // After:
        ///         x
        ///             switch
        ///             {
        ///             }
        /// // Before and after (unchanged):
        ///         x switch { }
        /// </code></example>
        internal (SwitchExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);
            bool governingMultiline =
                node.GoverningExpression.WillBeMultiline(options, indentationWalker, cancellationToken);

            // Predicted on the supplied node, the walker's cache key, so rewritten copies need no context.
            // An arm still sharing a line with sibling switch tokens measures its own width during reconciliation.
            FormattingOptions unboundedOptions =
                new(uint.MaxValue, options.IndentStyle, options.IndentSize, options.LineEnding);
            bool[] armsWillBeMultiline =
                node.Arms
                    .Select(
                        (arm, index) =>
                        {
                            SyntaxToken following =
                                index + 1 < node.Arms.Count
                                    ? node.Arms[index + 1].GetFirstToken()
                                    : node.CloseBraceToken;

                            bool isolatedOnLine =
                                indentationWalker.IsLeading(arm)
                                && !arm.GetLastToken()
                                    .Span
                                    .ConnectsOnTheSameLineWith(following.Span, node.SyntaxTree, cancellationToken);

                            return arm.WillBeMultiline(
                                isolatedOnLine ? options : unboundedOptions,
                                indentationWalker,
                                cancellationToken
                            );
                        }
                    )
                    .ToArray();

            // A keyword on its own line, after a separating break or a multiline governing expression, continues
            // one level in, and the body follows its line, as with does.
            bool keywordSeparated =
                !governingMultiline
                && !node.GoverningExpression.GetLastToken()
                    .Span
                    .ConnectsOnTheSameLineWith(node.SwitchKeyword.Span, node.SyntaxTree, cancellationToken);

            uint bodyIndentCount = governingMultiline || keywordSeparated ? indentCount + 1 : indentCount;

            (SwitchExpressionSyntax result, bool keywordChanged) =
                governingMultiline || keywordSeparated
                    ? node.ReformatBoundaries(
                        [node.GoverningExpression, node.SwitchKeyword],
                        BoundaryLayout.Structural(bodyIndentCount, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    )
                    : (node, false);

            (result, bool openerChanged) =
                result.ReformatBoundaries(
                    [result.SwitchKeyword, result.OpenBraceToken],
                    BoundaryLayout.Structural(
                        bodyIndentCount,
                        breakRequired:
                            governingMultiline
                            || keywordSeparated
                            || result.Arms.Count > 0
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            if (result.Arms.Count == 0)
            {
                // A separated empty body loses its gaps; its closer keeps its line, and a standalone comment
                // before it uses the arm level.
                (result, bool closerChanged) =
                    result.ReformatBoundaries(
                        [result.OpenBraceToken, result.CloseBraceToken],
                        BoundaryLayout.Structural(bodyIndentCount, breakRequired: false)
                            .WithCommentIndent(bodyIndentCount + 1),
                        options,
                        newLine,
                        cancellationToken
                    );

                return (result, keywordChanged || openerChanged || closerChanged);
            }

            (result, bool bodyChanged) =
                result.ReformatArms(options, bodyIndentCount, armsWillBeMultiline, newLine, cancellationToken);

            return (
                result,
                keywordChanged
                || openerChanged
                || bodyChanged
            );
        }

        /// <summary>
        /// Predicts whether this expression will be multiline after its own formatting: a nonempty body always
        /// chops, and an empty one is multiline when it already spans lines or its governing expression will.
        /// Read-only.
        /// </summary>
        /// <example>
        /// <c>x switch { _ =&gt; 0 }</c> returns true; <c>x switch { }</c> returns false.
        /// </example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.Arms.Count > 0
            || node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || node.GoverningExpression.WillBeMultiline(options, indentationWalker, cancellationToken);

        /// <summary>
        /// Places a nonempty body's arms and commas below an already separated <c>{</c>: arms start at baseline
        /// + 1, whitespace-only comma breaks join, <c>}</c> uses the baseline, and comments before <c>}</c> use
        /// baseline + 1. Adds a blank line beside each arm in <paramref name="armsWillBeMultiline"/>.
        /// </summary>
        /// <example>At baseline 2:
        /// <code>
        /// // Before:
        ///         {
        ///         1 =&gt; "a"
        ///             , &gt; 1
        ///             and &lt; 9
        ///                 =&gt; "b" }
        /// // After:
        ///         {
        ///             1 =&gt; "a",
        ///
        ///             &gt; 1
        ///             and &lt; 9
        ///                 =&gt; "b"
        ///         }
        /// </code></example>
        private (SwitchExpressionSyntax Node, bool Changed) ReformatArms(
            FormattingOptions options,
            uint indentCount,
            bool[] armsWillBeMultiline,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (SwitchExpressionSyntax result, bool commasJoined) = node.JoinCommas(cancellationToken);

            (result, bool firstChanged) =
                result.ReformatBoundaries(
                    [result.OpenBraceToken, result.Arms[0]],
                    BoundaryLayout.BlockStart(indentCount + 1),
                    options,
                    newLine,
                    cancellationToken
                );

            bool separatorsChanged = false;

            for (int index = 0; index < result.Arms.SeparatorCount; index++)
            {
                // A comma separated by protective trivia stays on its own line at the arm level.
                (result, bool commaChanged) =
                    result.ReformatBoundaries(
                        [result.Arms[index], result.Arms.GetSeparator(index)],
                        BoundaryLayout.Attached(indentCount + 1, breakRequired: false),
                        options,
                        newLine,
                        cancellationToken
                    );

                separatorsChanged |= commaChanged;

                if (index + 1 >= result.Arms.Count)
                {
                    continue;
                }

                (result, bool armChanged) =
                    result.ReformatBoundaries(
                        [result.Arms.GetSeparator(index), result.Arms[index + 1]],
                        BoundaryLayout.BetweenStatements(indentCount + 1),
                        options,
                        newLine,
                        cancellationToken
                    );

                separatorsChanged |= armChanged;
            }

            (result, bool gapsChanged) = result.EnsureMultilineArmGaps(armsWillBeMultiline, newLine, cancellationToken);

            SyntaxToken last =
                result.Arms.SeparatorCount == result.Arms.Count
                    ? result.Arms.GetSeparator(result.Arms.SeparatorCount - 1)
                    : result.Arms.Last().GetLastToken();

            (result, bool closerChanged) =
                result.ReformatBoundaries(
                    [last, result.CloseBraceToken],
                    BoundaryLayout.BlockEnd(indentCount, indentCount + 1),
                    options,
                    newLine,
                    cancellationToken
                );

            return (
                result,
                commasJoined
                || firstChanged
                || separatorsChanged
                || gapsChanged
                || closerChanged
            );
        }

        /// <summary>
        /// Joins whitespace-only breaks before commas without a separator; comment-guarded commas stay.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// 1 =&gt; "a"
        /// , _ =&gt; "b"
        /// // After this operation only:
        /// 1 =&gt; "a", _ =&gt; "b"
        /// </code></example>
        private (SwitchExpressionSyntax Node, bool Changed) JoinCommas(CancellationToken cancellationToken)
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            for (int index = 0; index < node.Arms.SeparatorCount; index++)
            {
                SyntaxToken previous = node.Arms[index].GetLastToken();
                SyntaxToken comma = node.Arms.GetSeparator(index);

                (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                    previous.JoinWhitespaceOnlyBoundary(comma, default, cancellationToken);

                if (changed)
                {
                    replacements[previous] = previous.WithTrailingTrivia(trailing);
                    replacements[comma] = comma.WithLeadingTrivia(leading);
                }
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
        }

        /// <summary>
        /// Ensures a blank line between a comma and the following arm when either adjacent arm is flagged as
        /// multiline. Larger gaps, comments, directives and disabled text are preserved.
        /// </summary>
        /// <example>With flags [false, true, false]:
        /// <code>
        /// // Before:
        /// 1 =&gt; "a",
        /// int n
        ///     when n &gt; 9
        ///     =&gt; "b",
        /// _ =&gt; "c"
        /// // After:
        /// 1 =&gt; "a",
        ///
        /// int n
        ///     when n &gt; 9
        ///     =&gt; "b",
        ///
        /// _ =&gt; "c"
        /// </code></example>
        private (SwitchExpressionSyntax Node, bool Changed) EnsureMultilineArmGaps(
            bool[] armsWillBeMultiline,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            for (int index = 0; index + 1 < node.Arms.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                // A break an arm's parts will join does not count, so the prediction alone decides.
                bool required = armsWillBeMultiline[index] || armsWillBeMultiline[index + 1];

                if (!required)
                {
                    continue;
                }

                SyntaxToken comma = node.Arms.GetSeparator(index);
                SyntaxToken first = node.Arms[index + 1].GetFirstToken();

                (SyntaxTriviaList trailing, SyntaxTriviaList leading) =
                    comma.EnsureBoundaryBlankLines(first, newLine, cancellationToken);

                if (trailing.Count != comma.TrailingTrivia.Count)
                {
                    replacements[comma] = comma.WithTrailingTrivia(trailing);
                }

                if (leading.Count != first.LeadingTrivia.Count)
                {
                    replacements[first] = first.WithLeadingTrivia(leading);
                }
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
        }
    }

    extension(SwitchExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this switch expression's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// x  switch  {  1 => "a" ,  _ => "b"  }
        /// // After:
        /// x switch { 1 => "a", _ => "b" }
        /// ]]></code></example>
        internal (SwitchExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this switch expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.GoverningExpression) => InlineSeparator.Space,
                _ when left.Is(node.SwitchKeyword) => InlineSeparator.Space,
                _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
                _ when left.IsSeparatorOf(node.Arms) => InlineSeparator.Space,
                _ when right.IsSeparatorOf(node.Arms) => InlineSeparator.None,
                _ when right.Is(node.CloseBraceToken) => InlineSeparator.Space,
                _ => null
            };
    }
}
