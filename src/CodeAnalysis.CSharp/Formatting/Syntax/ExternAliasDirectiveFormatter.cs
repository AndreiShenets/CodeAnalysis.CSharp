using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Normalizes authored keyword and identifier continuations at the directive baseline +1.</summary>
/// <example>With indentCount = 0, default options and a metadata reference aliased as Library:
/// <code>
/// // Before:
/// extern
/// alias
/// Library
///     ;
/// // After:
/// extern
///     alias
///     Library;
/// // Before (a comment protects the semicolon):
/// extern alias Library // reference
/// ;
/// // After (unchanged):
/// extern alias Library // reference
/// ;
/// </code></example>
internal sealed class ExternAliasDirectiveFormatter : SyntaxFormatter<ExternAliasDirectiveSyntax>
{
    internal static ExternAliasDirectiveFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ExternAliasDirectiveSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        ExternAliasDirectiveSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.ExternKeyword) => InlineSeparator.Space,
            _ when left.Is(node.AliasKeyword) => InlineSeparator.Space,
            _ when left.Is(node.Identifier) => InlineSeparator.None,
            _ => null
        };

    protected override void Join(ExternAliasDirectiveSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.Identifier, node.SemicolonToken, InlineSeparator.None);

    protected override void ReformatLayout(ExternAliasDirectiveSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        _ = context.ReformatBoundaries(
            [
                node.ExternKeyword,
                node.AliasKeyword,
                node.Identifier
            ],
            BoundaryLayout.Structural(indent + 1, false)
        );

        _ = context.ReformatBoundary(
            node.Identifier,
            node.SemicolonToken,
            BoundaryLayout.Structural(indent, false)
        );
    }
}
