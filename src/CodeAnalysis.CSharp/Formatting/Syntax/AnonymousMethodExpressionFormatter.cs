using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Formats the anonymous method's header and block boundaries through the shared anonymous-function layout.
/// </summary>
/// <example>At B = 0:
/// <code><![CDATA[
/// // Before:
/// static
/// delegate
///     (int x) { }
/// // After:
/// static
///     delegate (int x)
/// { }
/// ]]></code></example>
internal sealed class AnonymousMethodExpressionFormatter : SyntaxFormatter<AnonymousMethodExpressionSyntax>
{
    internal static AnonymousMethodExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(AnonymousMethodExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    private static InlineSeparator? InlineSeparatorFor(
        AnonymousMethodExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.DelegateKeyword) => InlineSeparator.Space,
            _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when left.Is(node.ParameterList) => InlineSeparator.Space,
            _ when left.Is(node.AsyncKeyword) => InlineSeparator.Space,
            _ => null
        };

    protected override void Join(AnonymousMethodExpressionSyntax node, FormatContext context) =>
        AnonymousFunctionExpressionFormatter.Join(node, context);

    protected override void ReformatLayout(AnonymousMethodExpressionSyntax node, FormatContext context) =>
        AnonymousFunctionExpressionFormatter.ReformatLayout(node, context, GetHeader(node));

    protected override bool WillBeMultiline(AnonymousMethodExpressionSyntax node, FormatContext context, bool includeWidth) =>
        AnonymousFunctionExpressionFormatter.WillBeMultiline(node, context, GetHeader(node), includeWidth);

    private static IReadOnlyList<SyntaxNodeOrToken> GetHeader(AnonymousMethodExpressionSyntax node) =>
        node.ParameterList is { } list
            ? [.. node.Modifiers, node.DelegateKeyword, list]
            : [.. node.Modifiers, node.DelegateKeyword];
}
