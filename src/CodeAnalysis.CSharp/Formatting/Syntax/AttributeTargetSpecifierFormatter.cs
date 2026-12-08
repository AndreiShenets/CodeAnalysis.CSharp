using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Joins a whitespace-only break before <c>:</c> with no separator; protective trivia keeps the <c>:</c> on its.</summary>
/// <example>At baseline 2 with default options:
/// <code>
/// // Before:
///         [method
///             : Obsolete]
/// // After (Changed = true):
///         [method: Obsolete]
/// </code></example>
internal sealed class AttributeTargetSpecifierFormatter : SyntaxFormatter<AttributeTargetSpecifierSyntax>
{
    internal static AttributeTargetSpecifierFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(AttributeTargetSpecifierSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        AttributeTargetSpecifierSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Identifier) => InlineSeparator.None,
            _ => null
        };

    protected override void Join(AttributeTargetSpecifierSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.Identifier, node.ColonToken, InlineSeparator.None);

    protected override void ReformatLayout(AttributeTargetSpecifierSyntax node, FormatContext context) =>
        _ = context.ReformatUnaryOperandBoundary(
            node.Identifier,
            node.ColonToken,
            context.GetBaseline(node)
        );

    protected override bool WillBeMultiline(
        AttributeTargetSpecifierSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.StaysSeparated(node.Identifier, node.ColonToken);
}
