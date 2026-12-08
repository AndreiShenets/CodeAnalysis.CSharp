using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="ArrayCreationExpressionSyntax"/>.</summary>
/// <example>At baseline 2:
/// <code>
/// // Before:
///         new
///
///             int[3]
///         new // keep
///         int[] { }
/// // After:
///         new int[3]
///         new // keep
///             int[]
///         { }
/// // Before and after (unchanged):
///         new int[] { 1, 2 }
/// </code></example>
internal sealed class ArrayCreationExpressionFormatter : SyntaxFormatter<ArrayCreationExpressionSyntax>
{
    internal static ArrayCreationExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ArrayCreationExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    protected override void Join(ArrayCreationExpressionSyntax node, FormatContext context)
    {
        _ = context.JoinWhitespaceOnly(node.NewKeyword, node.Type, InlineSeparator.Space);
    }

    protected override void ReformatLayout(ArrayCreationExpressionSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        bool initializerMultiline =
            (
                node.Initializer is { } initializer
                && context.WillBeMultiline(initializer)
            )
            || context.HasHeaderPartThatWillBeMultiline(node, node.Initializer);

        _ = context.PlaceHeaderBoundary(node.NewKeyword, node.Type, indent + 1);

        _ = context.ReformatInitializerPlacement(node, node.Initializer, indent, initializerMultiline);
    }

    protected override bool WillBeMultiline(
        ArrayCreationExpressionSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.IsMultilineByDirectParts(node, includeWidth)
        || (
            node.Initializer is { } initializer
            && context.PlacesInitializerBelowHeader(node, initializer)
        );

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ArrayCreationExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            child switch
            {
                _ when child.AsNode() is InitializerExpressionSyntax => (parent, 0u),
                _ => context.GetDefaultChildBaseline(parent, child)
            }
        );

    private static InlineSeparator? InlineSeparatorFor(
        ArrayCreationExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.NewKeyword) => InlineSeparator.Space,
            _ when left.Is(node.Type) => InlineSeparator.Space,
            _ => null
        };
}
