using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;

/// <summary>
/// Parentheses after an operator keyword such as <c>typeof</c>, <c>sizeof</c>, <c>default</c>, <c>checked</c> or
/// <c>__makeref</c>: joined to the keyword, and expanded with one entry per line when multiline.
/// </summary>
internal static class KeywordParenthesesLayout
{
    /// <summary>
    /// Joins a whitespace-only keyword/<c>(</c> break with <paramref name="keywordSeparator"/>; protective trivia
    /// keeps <c>(</c> below the keyword one level in. Multiline parentheses put each content node on its own line one
    /// level beyond their baseline and <c>)</c> at it; commas join their preceding content.
    /// </summary>
    /// <example>At expression level 2:
    /// <code>
    /// // Before:
    /// typeof(
    ///   List&lt;int&gt;)
    /// // After:
    /// typeof(
    ///             List&lt;int&gt;
    ///         )
    /// </code></example>
    internal static bool ReformatKeywordOperandParentheses(
        this FormatContext context,
        SyntaxNode node,
        SyntaxToken keyword,
        SyntaxToken openParen,
        IReadOnlyList<SyntaxNodeOrToken> contents,
        SyntaxToken closeParen,
        InlineSeparator keywordSeparator = InlineSeparator.None
    )
    {
        uint indentCount = context.GetBaseline(node);
        bool changed = context.JoinWhitespaceOnly(keyword, openParen, keywordSeparator);
        bool guarded = !changed && !context.OnSameLine(keyword, openParen);

        if (!changed)
        {
            changed =
                context.ReformatBoundary(
                    keyword,
                    openParen,
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false)
                );
        }

        if (!AreParenthesesMultiline(context, openParen, contents, closeParen))
        {
            return changed;
        }

        uint baseline =
            guarded
                ? indentCount + 1
                : indentCount;

        SyntaxNodeOrToken previous = openParen;

        foreach (SyntaxNodeOrToken content in contents)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            if (content.IsToken)
            {
                if (!context.JoinWhitespaceOnly(previous, content, InlineSeparator.None))
                {
                    changed |= context.ReformatBoundary(previous, content, EntryLayout(baseline, breakRequired: false));
                }
                else
                {
                    changed = true;
                }
            }
            else
            {
                changed |= context.ReformatBoundary(previous, content, EntryLayout(baseline, breakRequired: true));
            }

            previous = content;
        }

        changed |=
            context.ReformatBoundary(
                previous,
                closeParen,
                BoundaryLayout.Attached(baseline, breakRequired: true)
                    .WithCommentIndent(baseline + 1)
            );

        return changed;
    }

    /// <summary>
    /// Predicts keyword-operand parentheses: multiline when protective trivia keeps <c>(</c> below the keyword or
    /// the parentheses are multiline.
    /// </summary>
    internal static bool KeywordOperandParenthesesWillBeMultiline(
        this FormatContext context,
        SyntaxToken keyword,
        SyntaxToken openParen,
        IReadOnlyList<SyntaxNodeOrToken> contents,
        SyntaxToken closeParen,
        bool includeWidth
    ) =>
        context.StaysSeparated(keyword, openParen)
        || AreParenthesesMultiline(context, openParen, contents, closeParen, includeWidth);

    private static BoundaryLayout EntryLayout(uint baseline, bool breakRequired) =>
        BoundaryLayout.Attached(baseline + 1, breakRequired)
            .WithCommentIndent(baseline + 1);

    private static bool AreParenthesesMultiline(
        FormatContext context,
        SyntaxToken openParen,
        IReadOnlyList<SyntaxNodeOrToken> contents,
        SyntaxToken closeParen,
        bool includeWidth = true
    )
    {
        SyntaxToken previous = openParen;

        foreach (SyntaxNodeOrToken content in contents)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            if (!context.OnSameLine(previous, FormatContext.FirstToken(content)))
            {
                return true;
            }

            if (content.AsNode() is { } child && context.WillBeMultiline(child, includeWidth))
            {
                return true;
            }

            previous = FormatContext.LastToken(content);
        }

        return !context.OnSameLine(previous, closeParen);
    }
}
