#pragma warning disable RSEXPERIMENTAL006 // UnsafeExpressionSyntax is a preview Roslyn API.

using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Formats <c>unsafe (</c> keyword-operand parentheses through the shared layout: a whitespace-only keyword
/// break joins with one space, as the inline gap requires, and multiline contents start their own line at
/// baseline + 1 with <c>)</c> at baseline. The containing owner places <c>unsafe</c>; the expression keeps its
/// interior.
/// </summary>
/// <example>At baseline 2 with default options:
/// <code>
/// // Before:
///         unsafe (*p
///             )
/// // After:
///         unsafe (
///             *p
///         )
/// // Before and after (unchanged):
///         unsafe (*p)
/// </code></example>
internal sealed class UnsafeExpressionFormatter : SyntaxFormatter<UnsafeExpressionSyntax>
{
    internal static UnsafeExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(UnsafeExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        UnsafeExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Keyword) => InlineSeparator.Space,
            _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
            _ when left.Is(node.Expression) => InlineSeparator.None,
            _ => null
        };

    protected override void Join(UnsafeExpressionSyntax node, FormatContext context) =>
        context.JoinKeywordOperandParentheses(
            node.Keyword,
            node.OpenParenToken,
            [node.Expression],
            InlineSeparator.Space
        );

    protected override void ReformatLayout(UnsafeExpressionSyntax node, FormatContext context) =>
        _ = context.ReformatKeywordOperandParentheses(
            node,
            node.Keyword,
            node.OpenParenToken,
            [node.Expression],
            node.CloseParenToken
        );

    protected override bool WillBeMultiline(UnsafeExpressionSyntax node, FormatContext context, bool includeWidth) =>
        context.KeywordOperandParenthesesWillBeMultiline(
            node.Keyword,
            node.OpenParenToken,
            [node.Expression],
            node.CloseParenToken,
            includeWidth
        );

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        UnsafeExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetKeywordOperandChildBaseline(
            parent,
            child,
            parent.Keyword,
            parent.OpenParenToken,
            parent.CloseParenToken
        );
}
