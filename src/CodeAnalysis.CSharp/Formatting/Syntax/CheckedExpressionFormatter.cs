using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Formats <c>checked(</c> keyword-operand parentheses through the shared layout: a whitespace-only keyword break
/// joins with no separator, and multiline contents start their own line at baseline + 1 with <c>)</c> at
/// baseline. The containing owner places <c>checked</c>; the expression keeps its interior.
/// </summary>
/// <example>At baseline 2 with default options:
/// <code>
/// // Before:
///         checked(x + y
///             )
/// // After:
///         checked(
///             x + y
///         )
/// // Before and after (unchanged):
///         checked(x + y)
/// </code></example>
internal sealed class CheckedExpressionFormatter : SyntaxFormatter<CheckedExpressionSyntax>
{
    internal static CheckedExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(CheckedExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        CheckedExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Keyword) => InlineSeparator.None,
            _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
            _ when left.Is(node.Expression) => InlineSeparator.None,
            _ => null
        };

    protected override void Join(CheckedExpressionSyntax node, FormatContext context) =>
        context.JoinKeywordOperandParentheses(
            node.Keyword,
            node.OpenParenToken,
            [node.Expression]
        );

    protected override void ReformatLayout(CheckedExpressionSyntax node, FormatContext context) =>
        _ = context.ReformatKeywordOperandParentheses(
            node,
            node.Keyword,
            node.OpenParenToken,
            [node.Expression],
            node.CloseParenToken
        );

    protected override bool WillBeMultiline(CheckedExpressionSyntax node, FormatContext context, bool includeWidth) =>
        context.KeywordOperandParenthesesWillBeMultiline(
            node.Keyword,
            node.OpenParenToken,
            [node.Expression],
            node.CloseParenToken,
            includeWidth
        );

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        CheckedExpressionSyntax parent,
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
