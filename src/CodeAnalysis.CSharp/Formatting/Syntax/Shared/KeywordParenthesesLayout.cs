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
    /// Joins a whitespace-only keyword/<c>(</c> break with <paramref name="keywordSeparator"/> and each comma to its
    /// preceding content.
    /// </summary>
    internal static void JoinKeywordOperandParentheses(
        this FormatContext context,
        SyntaxToken keyword,
        SyntaxToken openParen,
        IReadOnlyList<SyntaxNodeOrToken> contents,
        InlineSeparator keywordSeparator = InlineSeparator.None
    )
    {
        _ = context.JoinWhitespaceOnly(keyword, openParen, keywordSeparator);

        for (int index = 1; index < contents.Count; index++)
        {
            if (contents[index].IsToken)
            {
                _ = context.JoinWhitespaceOnly(contents[index - 1], contents[index], InlineSeparator.None);
            }
        }
    }

    /// <summary>
    /// Places parentheses the Join stage left: protective trivia keeps <c>(</c> below the keyword one level in. Multiline parentheses put each content node on its own line one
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
        SyntaxToken closeParen
    )
    {
        uint indentCount = context.GetBaseline(node);
        bool guarded = !context.OnSameLine(keyword, openParen);

        bool changed =
            context.ReformatBoundary(
                keyword,
                openParen,
                BoundaryLayout.Structural(indentCount + 1, breakRequired: false)
            );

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

            changed |=
                context.ReformatBoundary(
                    previous,
                    content,
                    EntryLayout(baseline, breakRequired: !content.IsToken)
                );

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

    /// <summary>
    /// Resolves the child baseline for a keyword-operand expression (<c>typeof</c>, <c>sizeof</c>, <c>default</c>,
    /// <c>checked</c>, <c>unsafe</c>, <c>__makeref</c>, <c>__reftype</c>, <c>__refvalue</c>), including guarded
    /// parentheses when protective trivia keeps <c>(</c> below the keyword.
    /// </summary>
    internal static (SyntaxNodeOrToken Source, uint Offset) GetKeywordOperandChildBaseline(
        this FormatContext context,
        SyntaxNode parent,
        SyntaxNodeOrToken child,
        SyntaxToken keyword,
        SyntaxToken openParen,
        SyntaxToken closeParen
    )
    {
        (SyntaxNodeOrToken Source, uint Offset) relation =
            context.GetAttachedChildBaseline(parent, child)
            ?? (
                child.Is(closeParen)
                    ? (parent, 0u)
                    : context.GetDefaultChildBaseline(parent, child)
            );

        return context.ApplyGuardedParentheses(parent, child, keyword, openParen, closeParen, relation);
    }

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

            if (!context.OnSameLine(previous, context.FirstToken(content)))
            {
                return true;
            }

            if (content.AsNode() is { } child
                && context.WillBeMultiline(child, includeWidth)
            )
            {
                return true;
            }

            previous = context.LastToken(content);
        }

        return !context.OnSameLine(previous, closeParen);
    }
}
