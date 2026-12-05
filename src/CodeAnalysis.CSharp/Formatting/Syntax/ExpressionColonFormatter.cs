using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="ExpressionColonSyntax"/>.</summary>
/// <example>At baseline 2 with default options:
/// <code>
/// // Before:
///         bool a = c is { Inner.Length
///             : 0 };
/// // After:
///         bool a = c is { Inner.Length: 0 };
/// </code></example>
internal sealed class ExpressionColonFormatter : SyntaxFormatter<ExpressionColonSyntax>
{
    internal static ExpressionColonFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ExpressionColonSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    protected override void Join(ExpressionColonSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.Expression, node.ColonToken, InlineSeparator.None);

    protected override void ReformatLayout(ExpressionColonSyntax node, FormatContext context) =>
        _ = context.ReformatUnaryOperandBoundary(
            node.Expression,
            node.ColonToken,
            context.GetBaseline(node)
        );

    protected override bool WillBeMultiline(ExpressionColonSyntax node, FormatContext context, bool includeWidth) =>
        context.StaysSeparated(node.Expression, node.ColonToken)
        || context.WillBeMultiline(node.Expression, includeWidth: false);

    private static InlineSeparator? InlineSeparatorFor(
        ExpressionColonSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Expression) => InlineSeparator.None,
            _ => null
        };
}
