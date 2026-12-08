using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="StackAllocArrayCreationExpressionSyntax"/>.</summary>
/// <example>At baseline 2:
/// <code>
/// // Before:
///         stackalloc
///
///             int[3]
///         stackalloc // keep
///         int[] { }
/// // After:
///         stackalloc int[3]
///         stackalloc // keep
///             int[]
///         { }
/// // Before and after (unchanged):
///         stackalloc int[] { 1, 2 }
/// </code></example>
internal sealed class StackAllocArrayCreationExpressionFormatter
    : SyntaxFormatter<StackAllocArrayCreationExpressionSyntax>
{
    internal static StackAllocArrayCreationExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(
        StackAllocArrayCreationExpressionSyntax node,
        FormatContext context
    ) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    protected override void Join(StackAllocArrayCreationExpressionSyntax node, FormatContext context)
    {
        _ = context.JoinWhitespaceOnly(node.StackAllocKeyword, node.Type, InlineSeparator.Space);
    }

    protected override void ReformatLayout(StackAllocArrayCreationExpressionSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        bool initializerMultiline =
            (
                node.Initializer is { } initializer
                && context.WillBeMultiline(initializer)
            )
            || context.HasHeaderPartThatWillBeMultiline(node, node.Initializer);

        _ = context.PlaceHeaderBoundary(node.StackAllocKeyword, node.Type, indent + 1);

        _ = context.ReformatInitializerPlacement(node, node.Initializer, indent, initializerMultiline);
    }

    protected override bool WillBeMultiline(
        StackAllocArrayCreationExpressionSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.IsMultilineByDirectParts(node, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        StackAllocArrayCreationExpressionSyntax parent,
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
        StackAllocArrayCreationExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.StackAllocKeyword) => InlineSeparator.Space,
            _ when left.Is(node.Type) => InlineSeparator.Space,
            _ => null
        };
}
