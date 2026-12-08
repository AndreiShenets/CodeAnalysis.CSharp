using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Formats <c>__refvalue(</c> keyword-operand parentheses through the shared layout: a whitespace-only keyword break
/// joins with no separator, and multiline contents start their own lines at baseline + 1 with <c>)</c> at
/// baseline. The containing owner places <c>__refvalue</c>; the expression and type keep their interiors.
/// </summary>
/// <example>At baseline 2 with default options:
/// <code>
/// // Before:
///         __refvalue(r, int
///             )
/// // After:
///         __refvalue(
///             r,
///             int
///         )
/// // Before and after (unchanged):
///         __refvalue(r, int)
/// </code></example>
internal sealed class RefValueExpressionFormatter : SyntaxFormatter<RefValueExpressionSyntax>
{
    internal static RefValueExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(RefValueExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        RefValueExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Keyword) => InlineSeparator.None,
            _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
            _ when left.Is(node.Expression) => InlineSeparator.None,
            _ when left.Is(node.Comma) => InlineSeparator.Space,
            _ when left.Is(node.Type) => InlineSeparator.None,
            _ => null
        };

    protected override void Join(RefValueExpressionSyntax node, FormatContext context) =>
        context.JoinKeywordOperandParentheses(
            node.Keyword,
            node.OpenParenToken,
            [node.Expression, node.Comma, node.Type]
        );

    protected override void ReformatLayout(RefValueExpressionSyntax node, FormatContext context) =>
        _ = context.ReformatKeywordOperandParentheses(
            node,
            node.Keyword,
            node.OpenParenToken,
            [node.Expression, node.Comma, node.Type],
            node.CloseParenToken
        );

    protected override bool WillBeMultiline(RefValueExpressionSyntax node, FormatContext context, bool includeWidth) =>
        context.KeywordOperandParenthesesWillBeMultiline(
            node.Keyword,
            node.OpenParenToken,
            [node.Expression, node.Comma, node.Type],
            node.CloseParenToken,
            includeWidth
        );

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        RefValueExpressionSyntax parent,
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
