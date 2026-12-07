using System;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Aligns a multiline raw string (plain or <c>u8</c>) with its opener: the closing <c>"""</c> moves to the
/// opener's level when the opener leads its line, otherwise to one level past the code leading that line.
/// Every content line moves with it, so the value, line endings and relative indentation are unchanged.
/// The opener's placement and exterior trivia belong to the host; other literals stay unchanged.
/// </summary>
/// <example>At literal level 2 with default options:
/// <code>
/// // Before:
///         """
///             first
///               nested
///             """
/// // After:
///         """
///         first
///           nested
///         """
/// </code>
/// Before and after (unchanged): <c>"text"</c>, <c>"""text"""</c>.
/// </example>
internal sealed class LiteralExpressionFormatter
    : SyntaxFormatter<LiteralExpressionSyntax>
{
    internal static LiteralExpressionFormatter Instance { get; } = new();

    protected override void ReformatLayout(LiteralExpressionSyntax node, FormatContext context)
    {
        SyntaxToken token = node.Token;

        if (!token.IsKind(SyntaxKind.MultiLineRawStringLiteralToken)
            && !token.IsKind(SyntaxKind.Utf8MultiLineRawStringLiteralToken)
        )
        {
            return;
        }

        string text = context.GetText(token);
        ReadOnlySpan<char> oldIndentation = text.GetLastLineIndentation();
        string newIndentation = context.GetRawStringCloserIndentation(node);

        if (oldIndentation.SequenceEqual(newIndentation.AsSpan()))
        {
            return;
        }

        string? aligned =
            text.ReplaceRawStringIndentation(
                precedingLineBreak: null,
                followingCharacter: null,
                oldIndentation,
                newIndentation,
                context.CancellationToken
            );

        if (aligned is not null)
        {
            _ = context.WriteTokenText(token, aligned);
        }
    }
}
