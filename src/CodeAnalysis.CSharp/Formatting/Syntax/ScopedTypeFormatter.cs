using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of scoped type syntax.</summary>
/// <example>With statement level 2 and continuationIndentCount = 3:
/// <code>
/// // Before:
///         scoped
///
///         ref readonly int alias = ref f;
/// // After:
///         scoped
///             ref readonly int alias = ref f;
/// </code>
/// With max_line_length = 30, after the declaration moved its declarator:
/// <code>
/// // Before:
///         scoped ref readonly int
///             alias = ref f;
/// // After:
///         scoped
///             ref readonly int
///             alias = ref f;
/// </code>
/// </example>
internal sealed class ScopedTypeFormatter
    : SyntaxFormatter<ScopedTypeSyntax>
{
    internal static ScopedTypeFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ScopedTypeSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.ScopedKeyword) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(ScopedTypeSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node) + 1;
        bool typeMultiline = context.WillBeMultiline(node.Type);
        SyntaxToken typeStart = node.Type.GetFirstToken();

        _ = context.ReformatBoundary(
            node.ScopedKeyword,
            node.Type,
            BoundaryLayout.Structural(indentCount, breakRequired: typeMultiline)
        );

        bool startsHost = context.StartsHost(node);

        if (context.OnSameLine(node.ScopedKeyword, typeStart)
            && context.IsMaxLineLengthExceeded(typeStart)
            && !(
                startsHost
                && context.FollowsNarrowLeftPart(typeStart)
            )
            && !context.FitsAfterFollowingReduction(node, typeStart)
        )
        {
            _ = context.ReformatBoundary(
                node.ScopedKeyword,
                node.Type,
                BoundaryLayout.Structural(indentCount, breakRequired: true)
            );
        }
    }
}
