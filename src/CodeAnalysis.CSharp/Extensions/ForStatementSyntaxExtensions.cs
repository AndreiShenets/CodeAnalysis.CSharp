using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ForStatementSyntaxExtensions
{
    private const uint CompactHeaderLengthThreshold = 50;

    extension(ForStatementSyntax node)
    {
        /// <summary>
        /// Places the for statement's parentheses, header sections, initializer/incrementor entries and body.
        /// Joins a whitespace-only <c>for</c>/<c>(</c> break with one space; protective trivia keeps <c>(</c>
        /// on its own line at the statement baseline + 1, where the parentheses then take their baseline.
        /// The body always starts its own line: a block at the
        /// statement baseline, any other statement at baseline + 1, without blank lines before it.
        /// </summary>
        /// <remarks>
        /// The header expands when it is multiline (including a break after <c>(</c> or a guarded <c>)</c>),
        /// has a declaration, condition, initializer or incrementor that will be multiline, has several declarators (always
        /// chopped by their declaration), has a list of two or more entries and more than 50 columns of contents,
        /// or finally when its line is over width. Expanded, every
        /// section starts a line at baseline + 1, entries after the first in a list at baseline + 2, and
        /// <c>)</c> at the baseline; whitespace-only breaks before <c>;</c> and <c>,</c> join the preceding
        /// part and owned blank lines are removed. An authored break before <c>)</c> keeps the header expanded.
        /// The containing owner places the statement start; declaration, expression and body interiors
        /// remain unchanged.
        /// </remarks>
        /// <example>With statement level 2 and default options:
        /// <code>
        /// // Before:
        ///         for (i = 0, j = n; i &lt; j;
        ///             i++) continue;
        /// // After (Changed = true):
        ///         for (
        ///             i = 0,
        ///                 j = n;
        ///             i &lt; j;
        ///             i++
        ///         )
        ///             continue;
        /// // Before (the authored break before ')' keeps the header expanded):
        ///         for (int i = 0; i &lt; n; i++
        ///         ) continue;
        /// // After (Changed = true):
        ///         for (
        ///             int i = 0;
        ///             i &lt; n;
        ///             i++
        ///         )
        ///             continue;
        /// </code>
        /// </example>
        internal (ForStatementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            (SyntaxTriviaList trailing, SyntaxTriviaList leadingTrivia, bool joined) =
                node.ForKeyword.JoinWhitespaceOnlyBoundary(
                    node.OpenParenToken,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            ForStatementSyntax result =
                joined
                    ? node.WithForKeyword(node.ForKeyword.WithTrailingTrivia(trailing))
                        .WithOpenParenToken(node.OpenParenToken.WithLeadingTrivia(leadingTrivia))
                    : node;

            // Protective trivia keeps '(' below the keyword, moving the parentheses one level in.
            uint parenIndentCount =
                result.ForKeyword.Span.ConnectsOnTheSameLineWith(
                    result.OpenParenToken.Span,
                    result.SyntaxTree,
                    cancellationToken
                )
                    ? indentCount
                    : indentCount + 1;

            (result, bool openerChanged) =
                result.ReformatBoundaries(
                    [result.ForKeyword, result.OpenParenToken],
                    BoundaryLayout.Structural(parenIndentCount, breakRequired: false),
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

            bool expanded = result.RequiresHeaderExpansion(options, indentationWalker, cancellationToken);

            (result, bool headerChanged) =
                result.ReformatHeader(options, parenIndentCount, expanded, newLine, cancellationToken);

            bool widthChanged = false;

            // Measured last: the body always starts its own line, so only the header line remains.
            if (!expanded
                && result.CanExpandHeaderForWidth(indentationWalker.IsLeading(node), options, cancellationToken)
                && indentationWalker.IsMaxLineLengthExceeded(node, result, options)
            )
            {
                (result, widthChanged) =
                    result.ReformatHeader(options, parenIndentCount, expanded: true, newLine, cancellationToken);
            }

            return (
                result,
                joined
                || openerChanged
                || statementChanged
                || headerChanged
                || widthChanged
            );
        }

        /// <summary>
        /// Tests the header expansion triggers other than width: an authored break between the header's parts from
        /// <c>(</c> through its last part, a header part that will be multiline, a <c>)</c> separated by protective trivia, several declarators, or a list of two or more
        /// entries whose header contents exceed 50 columns. Reads only header positions and direct entry counts.
        /// </summary>
        /// <example>
        /// <code>
        /// // for (int i = 0, j = n; i &lt; j; i++)                       → true; declarators always chop
        /// // for (first = 0, last = n; first &lt;= last; first++, last--) → true; 51 columns with a list
        /// // for (int index = 0; index &lt; items.Length - 1; index += 2) → false; no list
        /// // for (i = 0; i &lt; n; i++
        /// // )                                                        → true; authored break before ")"
        /// </code></example>
        private bool RequiresHeaderExpansion(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken firstContent = node.OpenParenToken.GetNextToken();
            SyntaxToken lastContent = node.CloseParenToken.GetPreviousToken();

            // A break inside a header part belongs to that part, which predicts it below.
            if (node.HasBreakBetweenDirectParts(node.OpenParenToken, lastContent, cancellationToken))
            {
                return true;
            }

            // An authored break before ')' keeps the header expanded.
            if (!lastContent.Span.ConnectsOnTheSameLineWith(
                    node.CloseParenToken.Span,
                    node.SyntaxTree,
                    cancellationToken
                )
            )
            {
                return true;
            }

            // A header part that will be multiline, such as a binary unit that chops or a nested conditional in a
            // declarator's initializer, expands the header.
            if ((
                    node.Declaration is { } declaration
                    && declaration.WillBeMultiline(options, indentationWalker, cancellationToken)
                )
                || (
                    node.Condition is { } condition
                    && condition.WillBeMultiline(options, indentationWalker, cancellationToken)
                )
                || node.Initializers.Any(entry => entry.WillBeMultiline(options, indentationWalker, cancellationToken))
                || node.Incrementors.Any(entry => entry.WillBeMultiline(options, indentationWalker, cancellationToken))
            )
            {
                return true;
            }

            // The declaration always chops several declarators, which makes the header multiline.
            if (node.Declaration is { Variables.Count: > 1 })
            {
                return true;
            }

            bool hasList = node.Initializers.Count > 1 || node.Incrementors.Count > 1;

            return hasList
                && firstContent.IsSyntaxWidthExceeded(
                    lastContent,
                    CompactHeaderLengthThreshold,
                    options.IndentSize,
                    cancellationToken
                );
        }

        /// <summary>
        /// Identifies an inline <c>for (contents</c> header line whose expansion would gain width: the first
        /// header part shares the <c>(</c> line, <c>(</c> shares the <c>for</c> line, and the code before it is
        /// wider than one indentation level or the <c>for</c> does not lead its line.
        /// </summary>
        /// <example>With four-space indentation:
        /// <code>
        /// // for (int i = 0; i &lt; n; i++) → true; "for (" is five columns wide
        /// // for // keep
        /// //     (int i = 0; i &lt; n; i++) → false; "(" is a narrow left part
        /// </code></example>
        private bool CanExpandHeaderForWidth(
            bool leading,
            FormattingOptions options,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken firstContent = node.OpenParenToken.GetNextToken();

            bool openerInline =
                node.ForKeyword.Span.ConnectsOnTheSameLineWith(
                    node.OpenParenToken.Span,
                    node.SyntaxTree,
                    cancellationToken
                );

            return openerInline
                && !(leading && firstContent.FollowsNarrowLeftPart(options, cancellationToken));
        }

        /// <summary>
        /// Normalizes every boundary from <c>(</c> through <c>)</c>. Whitespace-only breaks before <c>;</c> and
        /// <c>,</c> join the preceding part. When <paramref name="expanded"/> is true, a line starts after
        /// <c>(</c> and after each <c>;</c> at baseline + 1, after each list comma at baseline + 2, and before
        /// <c>)</c> at the baseline; otherwise authored placement is kept and a whitespace-only break before
        /// <c>)</c> joins. Part interiors and inline spacing remain unchanged. <paramref name="indentCount"/> is
        /// the parentheses baseline: the statement baseline, or one level more after a guarded <c>(</c>.
        /// </summary>
        /// <example>With statement level 2, four-space indentation and <c>expanded = true</c>:
        /// <code>
        /// // Before:
        ///         for (i = 0
        ///             , j = n; i &lt; j; i++)
        /// // After (Changed = true):
        ///         for (
        ///             i = 0,
        ///                 j = n;
        ///             i &lt; j;
        ///             i++
        ///         )
        /// </code>
        /// </example>
        private (ForStatementSyntax Node, bool Changed) ReformatHeader(
            FormattingOptions options,
            uint indentCount,
            bool expanded,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            List<SyntaxNodeOrToken> parts = [node.OpenParenToken];

            if (node.Declaration is { } declaration)
            {
                parts.Add(declaration);
            }
            else
            {
                parts.AddRange(node.Initializers.GetWithSeparators());
            }

            parts.Add(node.FirstSemicolonToken);

            if (node.Condition is { } condition)
            {
                parts.Add(condition);
            }

            parts.Add(node.SecondSemicolonToken);
            parts.AddRange(node.Incrementors.GetWithSeparators());
            parts.Add(node.CloseParenToken);

            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            for (int index = 1; index < parts.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                SyntaxNodeOrToken previous = parts[index - 1];
                SyntaxNodeOrToken part = parts[index];

                bool previousIsSectionStart =
                    previous.IsKind(SyntaxKind.OpenParenToken)
                    || previous.IsKind(SyntaxKind.SemicolonToken);

                if (part.IsKind(SyntaxKind.CloseParenToken))
                {
                    NormalizeBoundary(previous, part, indentCount, required: expanded, join: !expanded);
                }
                else if (part.IsKind(SyntaxKind.CommaToken))
                {
                    NormalizeBoundary(previous, part, indentCount + 2, required: false, join: true);
                }
                else if (part.IsKind(SyntaxKind.SemicolonToken) && !previousIsSectionStart)
                {
                    NormalizeBoundary(previous, part, indentCount + 1, required: false, join: true);
                }
                else
                {
                    uint partIndentCount =
                        previous.IsKind(SyntaxKind.CommaToken)
                            ? indentCount + 2
                            : indentCount + 1;

                    NormalizeBoundary(previous, part, partIndentCount, required: expanded, join: false);
                }
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);

            // Only boundary edges move; a part's descendant lines never shift with its start.
            void NormalizeBoundary(
                SyntaxNodeOrToken preceding,
                SyntaxNodeOrToken following,
                uint partIndentCount,
                bool required,
                bool join
            )
            {
                SyntaxToken precedingToken =
                    preceding.IsNode
                        ? preceding.AsNode()!.GetLastToken()
                        : preceding.AsToken();

                (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                    precedingToken.ReformatBoundaryTrivia(
                        following,
                        BoundaryLayout.Structural(partIndentCount, required),
                        options,
                        newLine,
                        cancellationToken
                    );

                if (join)
                {
                    (SyntaxTriviaList joinedTrailing, SyntaxTriviaList joinedLeading, bool joined) =
                        precedingToken.JoinWhitespaceOnlyBoundary(following, default, cancellationToken);

                    if (joined)
                    {
                        trailing = joinedTrailing;
                        leading = joinedLeading;
                        trailingChanged = true;
                        leadingChanged = true;
                    }
                }

                if (trailingChanged)
                {
                    SyntaxToken current =
                        replacements.TryGetValue(precedingToken, out SyntaxToken replacement)
                            ? replacement
                            : precedingToken;

                    replacements[precedingToken] = current.WithTrailingTrivia(trailing);
                }

                if (leadingChanged)
                {
                    SyntaxToken token =
                        following.IsNode
                            ? following.AsNode()!.GetFirstToken()
                            : following.AsToken();

                    SyntaxToken current =
                        replacements.TryGetValue(token, out SyntaxToken replacement)
                            ? replacement
                            : token;

                    replacements[token] = current.WithLeadingTrivia(leading);
                }
            }
        }
    }

    extension(ForStatementSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this for statement's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// for  ( int i = 0 ;  i < 1 ;  i++ )  continue;
        /// // After:
        /// for (int i = 0; i < 1; i++) continue;
        /// ]]></code></example>
        internal (ForStatementSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this for statement's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                // Only a header with no parts keeps a space before the closer: for (; ; ).
                _ when left.Is(node.SecondSemicolonToken) && right.Is(node.CloseParenToken) =>
                    node.Declaration is null && node.Initializers.Count == 0 && node.Condition is null
                        ? InlineSeparator.Space
                        : InlineSeparator.None,
                _ when left.Is(node.ForKeyword) => InlineSeparator.Space,
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ when left.Is(node.Declaration) => InlineSeparator.None,
                _ when left.Is(node.FirstSemicolonToken) => InlineSeparator.Space,
                _ when left.Is(node.Condition) => InlineSeparator.None,
                _ when left.IsIn(node.Incrementors) => InlineSeparator.None,
                _ when left.Is(node.CloseParenToken) => InlineSeparator.Space,
                _ when left.IsIn(node.Initializers) => InlineSeparator.None,
                _ when left.IsSeparatorOf(node.Initializers) => InlineSeparator.Space,
                _ when left.IsSeparatorOf(node.Incrementors) => InlineSeparator.Space,
                _ when right.IsIn(node.Incrementors) => InlineSeparator.Space,
                _ => null
            };
    }
}
