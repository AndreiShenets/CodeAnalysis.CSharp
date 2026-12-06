using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Formats the lambda's header, arrow and body boundaries through the shared anonymous-function layout.
/// An attributed simple lambda (<c>[A] x => x</c>, CS8916) stays unchanged.
/// </summary>
/// <example>At B = 0:
/// <code><![CDATA[
/// // Before:
/// static
/// x => {
///     return x;
/// }
/// // After:
/// static
///     x =>
/// {
///     return x;
/// }
/// ]]></code></example>
internal sealed class SimpleLambdaExpressionFormatter : SyntaxFormatter<SimpleLambdaExpressionSyntax>
{
    internal static SimpleLambdaExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(SimpleLambdaExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    private static InlineSeparator? InlineSeparatorFor(
        SimpleLambdaExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Parameter) => InlineSeparator.Space,
            _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when left.Is(node.ArrowToken) => InlineSeparator.Space,
            _ when left.Is(node.AsyncKeyword) => InlineSeparator.Space,
            _ => null
        };

    protected override void Join(SimpleLambdaExpressionSyntax node, FormatContext context)
    {
        if (node.AttributeLists.Count == 0)
        {
            AnonymousFunctionExpressionFormatter.Join(node, context);
        }
    }

    protected override void ReformatLayout(SimpleLambdaExpressionSyntax node, FormatContext context)
    {
        if (node.AttributeLists.Count == 0)
        {
            AnonymousFunctionExpressionFormatter.ReformatLayout(node, context, GetHeader(node));
        }
    }

    protected override bool WillBeMultiline(SimpleLambdaExpressionSyntax node, FormatContext context, bool includeWidth) =>
        node.AttributeLists.Count > 0
            ? context.IsMultilineByDefault(node, includeWidth)
            : AnonymousFunctionExpressionFormatter.WillBeMultiline(node, context, GetHeader(node), includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        SimpleLambdaExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        AnonymousFunctionExpressionFormatter.GetLambdaChildBaseline(parent, child, context);

    private static IReadOnlyList<SyntaxNodeOrToken> GetHeader(SimpleLambdaExpressionSyntax node) =>
        [.. node.Modifiers, node.Parameter];
}
