using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats exterior attribute-sequence boundaries and the following identifier at the member baseline.</summary>
/// <example>
/// <code>
/// // Before:
/// enum E
/// {
///     Value
///         =
///             1,
/// }
/// // After the member's join; the value clause then places its value:
/// enum E
/// {
///     Value =
///             1,
/// }
/// </code></example>
internal sealed class EnumMemberDeclarationFormatter : SyntaxFormatter<EnumMemberDeclarationSyntax>
{
    internal static EnumMemberDeclarationFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(EnumMemberDeclarationSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        EnumMemberDeclarationSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Identifier) => InlineSeparator.Space,
            _ when right.Is(node.Identifier) => InlineSeparator.Space,
            _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
            _ => null
        };

    protected override void Join(EnumMemberDeclarationSyntax node, FormatContext context)
    {
        if (node.EqualsValue is { } clause
            && !context.OnSameLine(node.Identifier, clause.EqualsToken)
            && !context.OnSameLine(clause.EqualsToken, clause.Value)
        )
        {
            _ = context.JoinWhitespaceOnly(node.Identifier, clause.EqualsToken, InlineSeparator.Space);
        }
    }

    protected override void ReformatLayout(EnumMemberDeclarationSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        _ = context.ReformatAttributeSequence(node, indent);
    }

    protected override bool WillBeMultiline(
        EnumMemberDeclarationSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.IsMultilineByDefault(node, includeWidth)
        || context.WillSplitAttributeSequence(node, includeWidth);
}
