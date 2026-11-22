using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

/// <summary>
/// Shared layout of keyword-operand parentheses: an expression keyword followed by parenthesized contents, such as
/// <c>unsafe (*p)</c>, <c>checked(x + y)</c>, <c>typeof(int)</c> or <c>__refvalue(r, int)</c>. Each syntax class
/// supplies its own keyword, parentheses and direct contents; the contents keep their interiors.
/// </summary>
internal static class KeywordOperandParenthesesExtensions
{
    extension<TNode>(TNode node) where TNode : ExpressionSyntax
    {
        /// <summary>
        /// Formats the keyword / <c>(</c> boundary and the parentheses. A whitespace-only keyword break, including
        /// blank lines, joins with the owner's <paramref name="keywordSeparator"/>: none by default, one space after
        /// <c>unsafe</c>. Protective trivia keeps <c>(</c> on its own
        /// line at the node's baseline + 1, which then serves as the parentheses' baseline. When the contents will be
        /// multiline, or an authored break follows <c>(</c>, separates entries or precedes <c>)</c>, each entry starts
        /// its own line at baseline + 1 and <c>)</c> its own line at baseline; whitespace-only entry / comma breaks
        /// join, structural gaps are removed, and standalone comments before <c>)</c> use baseline + 1. Compact
        /// parentheses stay unchanged; no width-driven break is selected. The containing owner places the keyword.
        /// </summary>
        /// <remarks>
        /// The supplied tokens and contents must belong to this node snapshot, in source order; contents are the
        /// direct entries and commas between the parentheses. Call on the original node with its context intact.
        /// </remarks>
        /// <example>At node baseline 2 with default options:
        /// <code>
        /// // Before:
        ///         unsafe
        ///
        ///         (*p)
        /// // After (keywordSeparator = one space):
        ///         unsafe (*p)
        /// // Before:
        ///         __refvalue(r,
        ///             int)
        /// // After:
        ///         __refvalue(
        ///             r,
        ///             int
        ///         )
        /// // Before:
        ///         unsafe // why
        ///         (*a || *b || *c || *d)
        /// // After (the binary then chops through its own visit):
        ///         unsafe // why
        ///             (
        ///                 *a
        ///                 || *b
        ///                 || *c
        ///                 || *d
        ///             )
        /// // Before and after (unchanged; inline spacing is set before layout):
        ///         checked(x + y)
        /// </code></example>
        internal (TNode Node, bool Changed) ReformatKeywordOperandParentheses(
            SyntaxToken keyword,
            SyntaxToken openParen,
            IReadOnlyList<SyntaxNodeOrToken> contents,
            SyntaxToken closeParen,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken,
            SyntaxTriviaList keywordSeparator = default
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            (SyntaxTriviaList keywordTrailing, SyntaxTriviaList openLeading, bool joined) =
                keyword.JoinWhitespaceOnlyBoundary(openParen, keywordSeparator, cancellationToken);

            bool guarded =
                !joined
                && !keyword.Span.ConnectsOnTheSameLineWith(openParen.Span, node.SyntaxTree, cancellationToken);

            if (joined)
            {
                SetTrailing(keyword, keywordTrailing);
                SetLeading(openParen, openLeading);
            }
            else
            {
                Normalize(keyword, openParen, BoundaryLayout.Structural(indentCount + 1, breakRequired: false));
            }

            bool expanded =
                node.AreParenthesesMultiline(
                    openParen,
                    contents,
                    closeParen,
                    options,
                    indentationWalker,
                    cancellationToken
                );

            if (expanded)
            {
                uint baseline =
                    guarded
                        ? indentCount + 1
                        : indentCount;

                SyntaxToken previous = openParen;

                for (int index = 0; index < contents.Count; index++)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    SyntaxNodeOrToken content = contents[index];

                    if (content.IsToken)
                    {
                        (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool commaJoined) =
                            previous.JoinWhitespaceOnlyBoundary(content, default, cancellationToken);

                        if (commaJoined)
                        {
                            SetTrailing(previous, trailing);
                            SetLeading(content.AsToken(), leading);
                        }
                        else
                        {
                            Normalize(previous, content, EntryLayout(baseline, breakRequired: false));
                        }

                        previous = content.AsToken();
                    }
                    else
                    {
                        Normalize(previous, content, EntryLayout(baseline, breakRequired: true));
                        previous = content.AsNode()!.GetLastToken();
                    }
                }

                Normalize(
                    previous,
                    closeParen,
                    BoundaryLayout.Attached(baseline, breakRequired: true)
                        .WithCommentIndent(baseline + 1)
                );
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);

            static BoundaryLayout EntryLayout(uint baseline, bool breakRequired) =>
                BoundaryLayout.Attached(baseline + 1, breakRequired)
                    .WithCommentIndent(baseline + 1);

            void Normalize(SyntaxToken preceding, SyntaxNodeOrToken following, BoundaryLayout layout)
            {
                (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                    preceding.ReformatBoundaryTrivia(following, layout, options, newLine, cancellationToken);

                if (trailingChanged)
                {
                    SetTrailing(preceding, trailing);
                }

                if (leadingChanged)
                {
                    SetLeading(
                        following.IsNode
                            ? following.AsNode()!.GetFirstToken()
                            : following.AsToken(),
                        leading
                    );
                }
            }

            void SetTrailing(SyntaxToken token, SyntaxTriviaList trivia)
            {
                SyntaxToken current = replacements.TryGetValue(token, out SyntaxToken replacement) ? replacement : token;
                replacements[token] = current.WithTrailingTrivia(trivia);
            }

            void SetLeading(SyntaxToken token, SyntaxTriviaList trivia)
            {
                SyntaxToken current = replacements.TryGetValue(token, out SyntaxToken replacement) ? replacement : token;
                replacements[token] = current.WithLeadingTrivia(trivia);
            }
        }

        /// <summary>
        /// Predicts whether these keyword-operand parentheses will be multiline after formatting: protective trivia
        /// keeps <c>(</c> below the keyword, a break remains at an owned boundary between the parentheses, or an
        /// entry will be multiline through its own formatting. A whitespace-only keyword break joins. Read-only.
        /// </summary>
        /// <example>
        /// <c>unsafe (*p)</c> and a whitespace-separated <c>unsafe</c> / <c>(*p)</c>: false.
        /// <c>unsafe // why</c> / <c>(*p)</c>: true. <c>checked(isA || isB || isC || isD)</c>: true, the binary chops.
        /// </example>
        internal bool KeywordOperandParenthesesWillBeMultiline(
            SyntaxToken keyword,
            SyntaxToken openParen,
            IReadOnlyList<SyntaxNodeOrToken> contents,
            SyntaxToken closeParen,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            bool separated =
                !keyword.Span.ConnectsOnTheSameLineWith(openParen.Span, node.SyntaxTree, cancellationToken);

            (_, _, bool joinable) = keyword.JoinWhitespaceOnlyBoundary(openParen, default, cancellationToken);

            return (separated && !joinable)
                || node.AreParenthesesMultiline(
                    openParen,
                    contents,
                    closeParen,
                    options,
                    indentationWalker,
                    cancellationToken
                );
        }

        /// <summary>
        /// Decides whether the parentheses are authored multiline: a break remains at an owned boundary between
        /// <c>(</c> and <c>)</c>, or an entry will be multiline through its own formatting. A break inside an entry
        /// that its owner will join does not count. Mirrors comma-list classification for direct, non-list contents.
        /// Read-only.
        /// </summary>
        /// <example>
        /// <c>checked(x + y)</c>: false. <c>checked(x + y</c> / <c>)</c> and <c>__refvalue(r,</c> / <c>int)</c>: true.
        /// </example>
        private bool AreParenthesesMultiline(
            SyntaxToken openParen,
            IReadOnlyList<SyntaxNodeOrToken> contents,
            SyntaxToken closeParen,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken previous = openParen;

            for (int index = 0; index < contents.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                SyntaxNodeOrToken content = contents[index];

                SyntaxToken first =
                    content.IsNode
                        ? content.AsNode()!.GetFirstToken()
                        : content.AsToken();

                if (!previous.Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, cancellationToken))
                {
                    return true;
                }

                if (content.IsNode && content.AsNode()!.WillBeMultiline(options, indentationWalker, cancellationToken))
                {
                    return true;
                }

                previous =
                    content.IsNode
                        ? content.AsNode()!.GetLastToken()
                        : content.AsToken();
            }

            return !previous.Span.ConnectsOnTheSameLineWith(closeParen.Span, node.SyntaxTree, cancellationToken);
        }
    }
}
