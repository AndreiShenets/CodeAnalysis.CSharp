using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Formats the lambda's attribute, header, arrow and body boundaries through the shared anonymous-function
/// layout. The parent places the lambda; parameter-list, return-type and body interiors keep their owners.
/// </summary>
/// <example>At B = 0:
/// <code><![CDATA[
/// // Before:
/// [A] static
/// int
///
/// (int x) => {
///     return x;
/// }
/// // After:
/// [A]
/// static
///     int (int x) =>
/// {
///     return x;
/// }
/// ]]></code></example>
internal sealed class ParenthesizedLambdaExpressionFormatter
    : SyntaxFormatter<ParenthesizedLambdaExpressionSyntax>
{
    internal static ParenthesizedLambdaExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ParenthesizedLambdaExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        ParenthesizedLambdaExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.ParameterList) => InlineSeparator.Space,
            _ when left.Is(node.ArrowToken) => InlineSeparator.Space,
            _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when left.Is(node.ReturnType) => InlineSeparator.Space,
            _ when left.Is(node.AsyncKeyword) => InlineSeparator.Space,
            _ when right.Is(node.ParameterList) => InlineSeparator.Space,
            _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
            _ => null
        };

    protected override void Join(ParenthesizedLambdaExpressionSyntax node, FormatContext context) =>
        AnonymousFunctionExpressionFormatter.Join(node, context);

    protected override void ReformatLayout(ParenthesizedLambdaExpressionSyntax node, FormatContext context) =>
        AnonymousFunctionExpressionFormatter.ReformatLayout(node, context, GetHeader(node));

    protected override bool WillBeMultiline(
        ParenthesizedLambdaExpressionSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        AnonymousFunctionExpressionFormatter.WillBeMultiline(node, context, GetHeader(node), includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ParenthesizedLambdaExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        AnonymousFunctionExpressionFormatter.GetLambdaChildBaseline(parent, child, context);

    private static IReadOnlyList<SyntaxNodeOrToken> GetHeader(ParenthesizedLambdaExpressionSyntax node) =>
        [
            .. node.Modifiers,
            .. node.ReturnType is { } type ? new[] { type } : [],
            node.ParameterList
        ];
}
