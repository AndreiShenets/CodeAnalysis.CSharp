using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="NameColonSyntax"/>.</summary>
/// <example>At baseline 2 with default options:
/// <code>
/// // Before:
///         M(value
///             : 1);
/// // After:
///         M(value: 1);
/// </code></example>
internal sealed class NameColonFormatter : SyntaxFormatter<NameColonSyntax>
{
    internal static NameColonFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(NameColonSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    protected override void Join(NameColonSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.Name, node.ColonToken, InlineSeparator.None);

    protected override void ReformatLayout(NameColonSyntax node, FormatContext context) =>
        _ = context.ReformatUnaryOperandBoundary(
            node.Name,
            node.ColonToken,
            context.GetBaseline(node)
        );

    protected override bool WillBeMultiline(NameColonSyntax node, FormatContext context, bool includeWidth) =>
        context.StaysSeparated(node.Name, node.ColonToken)
        || context.WillBeMultiline(node.Name, includeWidth: false);

    private static InlineSeparator? InlineSeparatorFor(
        NameColonSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Name) => InlineSeparator.None,
            _ => null
        };
}
