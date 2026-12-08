using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Formats <c>typeof(</c> keyword-operand parentheses through the shared layout: a whitespace-only keyword break
/// joins with no separator, and multiline contents start their own line at baseline + 1 with <c>)</c> at
/// baseline. The containing owner places <c>typeof</c>; the type keeps its interior.
/// </summary>
/// <example>At baseline 2 with default options:
/// <code>
/// // Before:
///         typeof(int
///             )
/// // After:
///         typeof(
///             int
///         )
/// // Before and after (unchanged):
///         typeof(int)
/// </code></example>
internal sealed class TypeOfExpressionFormatter : SyntaxFormatter<TypeOfExpressionSyntax>
{
    internal static TypeOfExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(TypeOfExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        TypeOfExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Keyword) => InlineSeparator.None,
            _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
            _ when left.Is(node.Type) => InlineSeparator.None,
            _ => null
        };

    protected override void Join(TypeOfExpressionSyntax node, FormatContext context) =>
        context.JoinKeywordOperandParentheses(node.Keyword, node.OpenParenToken, [node.Type]);

    protected override void ReformatLayout(TypeOfExpressionSyntax node, FormatContext context) =>
        _ = context.ReformatKeywordOperandParentheses(
            node,
            node.Keyword,
            node.OpenParenToken,
            [node.Type],
            node.CloseParenToken
        );

    protected override bool WillBeMultiline(TypeOfExpressionSyntax node, FormatContext context, bool includeWidth) =>
        context.KeywordOperandParenthesesWillBeMultiline(
            node.Keyword,
            node.OpenParenToken,
            [node.Type],
            node.CloseParenToken,
            includeWidth
        );

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        TypeOfExpressionSyntax parent,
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
