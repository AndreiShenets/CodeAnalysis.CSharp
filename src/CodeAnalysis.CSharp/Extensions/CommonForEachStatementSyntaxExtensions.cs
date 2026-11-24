using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

/// <summary>
/// Foreach statement layout shared by <see cref="ForEachStatementSyntax"/> and
/// <see cref="ForEachVariableStatementSyntax"/>. Each concrete class supplies its iteration-variable parts;
/// everything from <c>in</c> onward is identical.
/// </summary>
internal static class CommonForEachStatementSyntaxExtensions
{
    extension<TNode>(TNode node) where TNode : CommonForEachStatementSyntax
    {
        /// <summary>
        /// Places the foreach keywords, parentheses, header sections and body. Joins whitespace-only
        /// <c>await</c>/<c>foreach</c> and <c>foreach</c>/<c>(</c> breaks with one space; protective trivia keeps
        /// <c>foreach</c> or <c>(</c> on its own line one level in, and the parentheses take that line's level.
        /// The body always starts its own line: a block at the statement baseline, any other statement,
        /// including an empty one, at baseline + 1.
        /// </summary>
        /// <remarks>
        /// The header expands when it is multiline from <c>(</c> through its last part (including any authored
        /// break), when a guarded <c>)</c> cannot join, or finally when its line is over width. Expanded, the
        /// iteration variable and <c>in</c> source each start a line at the parentheses baseline + 1 and
        /// <c>)</c> returns to the baseline. Whitespace-only breaks inside a section join with one space; a
        /// guarded part keeps its own line. Otherwise a whitespace-only break before <c>)</c> joins. The containing
        /// owner places the statement start; variable, type, source and body interiors remain unchanged.
        /// </remarks>
        /// <example>With statement level 2 and default options:
        /// <code>
        /// // Before:
        ///         foreach (var item
        ///             in items) continue;
        /// // After (Changed = true):
        ///         foreach (
        ///             var item
        ///             in items
        ///         )
        ///             continue;
        /// // Before:
        ///         await
        ///             foreach (var item in items) continue;
        /// // After (Changed = true):
        ///         await foreach (var item in items)
        ///             continue;
        /// </code>
        /// </example>
        internal (TNode Node, bool Changed) ReformatForEachLayout(
            Func<TNode, IReadOnlyList<SyntaxNodeOrToken>> getVariableParts,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);
            SyntaxTriviaList space = SyntaxFactory.TriviaList(SyntaxFactory.Space);
            TNode result = node;
            bool changed = false;
            uint keywordIndentCount = indentCount;

            if (result.AwaitKeyword.IsKind(SyntaxKind.AwaitKeyword))
            {
                (result, bool awaitJoined) =
                    result.JoinTokens(result.AwaitKeyword, result.ForEachKeyword, space, cancellationToken);

                // Protective trivia keeps foreach below await, one level in.
                keywordIndentCount =
                    result.AwaitKeyword.Span.ConnectsOnTheSameLineWith(
                        result.ForEachKeyword.Span,
                        result.SyntaxTree,
                        cancellationToken
                    )
                        ? indentCount
                        : indentCount + 1;

                (result, bool keywordChanged) =
                    result.ReformatBoundaries(
                        [result.AwaitKeyword, result.ForEachKeyword],
                        BoundaryLayout.Structural(keywordIndentCount, breakRequired: false),
                        options,
                        newLine,
                        cancellationToken
                    );

                changed = awaitJoined || keywordChanged;
            }

            (result, bool openerJoined) =
                result.JoinTokens(result.ForEachKeyword, result.OpenParenToken, space, cancellationToken);

            // Protective trivia keeps '(' below the keyword, moving the parentheses one level in.
            uint parenIndentCount =
                result.ForEachKeyword.Span.ConnectsOnTheSameLineWith(
                    result.OpenParenToken.Span,
                    result.SyntaxTree,
                    cancellationToken
                )
                    ? keywordIndentCount
                    : keywordIndentCount + 1;

            (result, bool openerChanged) =
                result.ReformatBoundaries(
                    [result.ForEachKeyword, result.OpenParenToken],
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

            // A source or iteration variable that will become multiline after its own formatting expands the header
            // now, not on a later fix.
            bool expanded =
                result.RequiresHeaderExpansion(cancellationToken)
                || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken)
                || getVariableParts(node).Any(
                    part => part.AsNode() is { } variable
                        && variable.WillBeMultiline(options, indentationWalker, cancellationToken)
                );

            (result, bool headerChanged) =
                result.ReformatHeader(
                    getVariableParts,
                    parenIndentCount,
                    expanded,
                    options,
                    newLine,
                    cancellationToken
                );

            bool widthChanged = false;

            // Measured last: the body always starts its own line, so only the header line remains.
            if (!expanded
                && result.CanExpandHeaderForWidth(indentationWalker.IsLeading(node), options, cancellationToken)
                && indentationWalker.IsMaxLineLengthExceeded(node, result, result.OpenParenToken, options)
            )
            {
                (result, widthChanged) =
                    result.ReformatHeader(
                        getVariableParts,
                        parenIndentCount,
                        expanded: true,
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            return (
                result,
                changed
                || openerJoined
                || openerChanged
                || statementChanged
                || headerChanged
                || widthChanged
            );
        }

        /// <summary>
        /// Joins a whitespace-only boundary between two of this statement's tokens with the separator.
        /// Protective trivia leaves the boundary unchanged.
        /// </summary>
        /// <example>With a space separator:
        /// <code>
        /// // Before:
        /// foreach
        ///     (var item in items)
        /// // After (Changed = true):
        /// foreach (var item in items)
        /// // Before and After (Changed = false; the comment protects the break):
        /// foreach // keep
        ///     (var item in items)
        /// </code></example>
        private (TNode Node, bool Changed) JoinTokens(
            SyntaxToken preceding,
            SyntaxToken following,
            SyntaxTriviaList separator,
            CancellationToken cancellationToken
        )
        {
            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                preceding.JoinWhitespaceOnlyBoundary(following, separator, cancellationToken);

            return joined
                ? (
                    node.ReplaceTokens(
                        [preceding, following],
                        (original, _) =>
                            original == preceding
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    ),
                    true
                )
                : (node, false);
        }

        /// <summary>
        /// Tests the header expansion triggers other than width: a multiline header from <c>(</c> through its
        /// last part, including any authored break between parts, or a <c>)</c> separated by protective trivia.
        /// Reads only header positions.
        /// </summary>
        /// <example>
        /// <code>
        /// // foreach (var item in items)          → false
        /// // foreach (var item
        /// //     in items)                        → true; authored break before in
        /// // foreach (var item in items
        /// // )                                    → true; authored break before ")"
        /// </code></example>
        private bool RequiresHeaderExpansion(CancellationToken cancellationToken)
        {
            SyntaxToken lastContent = node.CloseParenToken.GetPreviousToken();

            if (TextSpan.FromBounds(node.OpenParenToken.SpanStart, lastContent.Span.End)
                .IsMultiline(node.SyntaxTree, cancellationToken)
            )
            {
                return true;
            }

            // An authored break before ')' keeps the header expanded.
            return !lastContent.Span.ConnectsOnTheSameLineWith(
                node.CloseParenToken.Span,
                node.SyntaxTree,
                cancellationToken
            );
        }

        /// <summary>
        /// Identifies an inline <c>foreach (variable</c> header line whose expansion would gain width: the first
        /// header part shares the <c>(</c> line, <c>(</c> shares the <c>foreach</c> line, and the code before it
        /// is wider than one indentation level or the statement does not lead its line.
        /// </summary>
        /// <example>With four-space indentation:
        /// <code>
        /// // foreach (var item in items) → true; "foreach (" is nine columns wide
        /// // foreach // keep
        /// //     (var item in items)     → false; "(" is a narrow left part
        /// </code></example>
        private bool CanExpandHeaderForWidth(
            bool leading,
            FormattingOptions options,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken firstContent = node.OpenParenToken.GetNextToken();

            bool openerInline =
                node.ForEachKeyword.Span.ConnectsOnTheSameLineWith(
                    node.OpenParenToken.Span,
                    node.SyntaxTree,
                    cancellationToken
                );

            return openerInline
                && !(leading && firstContent.FollowsNarrowLeftPart(options, cancellationToken));
        }

        /// <summary>
        /// Normalizes every boundary from <c>(</c> through <c>)</c>. Whitespace-only breaks between variable parts
        /// and after <c>in</c> join with one space; a guarded name continues its type one level in, a guarded
        /// source stays at the section level. When <paramref name="expanded"/> is true, a line starts after
        /// <c>(</c> and before <c>in</c> at baseline + 1 and before <c>)</c> at the baseline; otherwise authored
        /// placement is kept and a whitespace-only break before <c>)</c> joins. Part interiors and inline spacing
        /// remain unchanged. <paramref name="indentCount"/> is the parentheses baseline.
        /// </summary>
        /// <example>With statement level 2, four-space indentation and <c>expanded = true</c>:
        /// <code>
        /// // Before:
        ///         foreach (int
        ///             item in
        ///                 values)
        /// // After (Changed = true):
        ///         foreach (
        ///             int item
        ///             in values
        ///         )
        /// </code>
        /// </example>
        private (TNode Node, bool Changed) ReformatHeader(
            Func<TNode, IReadOnlyList<SyntaxNodeOrToken>> getVariableParts,
            uint indentCount,
            bool expanded,
            FormattingOptions options,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            IReadOnlyList<SyntaxNodeOrToken> variableParts = getVariableParts(node);
            int variablePartCount = variableParts.Count;
            SyntaxTriviaList space = SyntaxFactory.TriviaList(SyntaxFactory.Space);
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            NormalizeBoundary(node.OpenParenToken, variableParts[0], indentCount + 1, required: expanded, join: null);

            for (int index = 1; index < variablePartCount; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                NormalizeBoundary(
                    variableParts[index - 1],
                    variableParts[index],
                    indentCount + 2,
                    required: false,
                    join: space
                );
            }

            NormalizeBoundary(
                variableParts[variablePartCount - 1],
                node.InKeyword,
                indentCount + 1,
                required: expanded,
                join: null
            );

            NormalizeBoundary(node.InKeyword, node.Expression, indentCount + 1, required: false, join: space);

            NormalizeBoundary(
                node.Expression,
                node.CloseParenToken,
                indentCount,
                required: expanded,
                join: expanded ? null : default(SyntaxTriviaList)
            );

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);

            // Only boundary edges move; a part's descendant lines never shift with its start.
            void NormalizeBoundary(
                SyntaxNodeOrToken preceding,
                SyntaxNodeOrToken following,
                uint partIndentCount,
                bool required,
                SyntaxTriviaList? join
            )
            {
                SyntaxToken precedingToken =
                    preceding.IsNode
                        ? preceding.AsNode()!.GetLastToken()
                        : preceding.AsToken();

                SyntaxToken followingToken =
                    following.IsNode
                        ? following.AsNode()!.GetFirstToken()
                        : following.AsToken();

                (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                    precedingToken.ReformatBoundaryTrivia(
                        following,
                        BoundaryLayout.Structural(partIndentCount, required),
                        options,
                        newLine,
                        cancellationToken
                    );

                if (join is { } separator)
                {
                    (SyntaxTriviaList joinedTrailing, SyntaxTriviaList joinedLeading, bool joined) =
                        precedingToken.JoinWhitespaceOnlyBoundary(following, separator, cancellationToken);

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
                    SyntaxToken current =
                        replacements.TryGetValue(followingToken, out SyntaxToken replacement)
                            ? replacement
                            : followingToken;

                    replacements[followingToken] = current.WithLeadingTrivia(leading);
                }
            }
        }
    }
}
