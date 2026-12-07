using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="ImplicitObjectCreationExpressionSyntax"/>.</summary>
/// <example>At baseline 2:
/// <code>
/// // Before:
///         new
///             (1, 2)
///         new() {
///             A = 1
///         }
/// // After:
///         new(1, 2)
///         new()
///         {
///             A = 1
///         }
/// // Before and after (unchanged):
///         new (1, 2)
/// </code></example>
internal sealed class ImplicitObjectCreationExpressionFormatter
    : SyntaxFormatter<ImplicitObjectCreationExpressionSyntax>
{
    internal static ImplicitObjectCreationExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(
        ImplicitObjectCreationExpressionSyntax node,
        FormatContext context
    ) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    protected override void Join(ImplicitObjectCreationExpressionSyntax node, FormatContext context)
    {
        _ = context.JoinWhitespaceOnly(node.NewKeyword, node.ArgumentList, InlineSeparator.None);
    }

    protected override void ReformatLayout(ImplicitObjectCreationExpressionSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        bool initializerMultiline =
            (
                node.Initializer is not null
                && context.WillBeMultiline(node.Initializer)
            )
            || context.HasHeaderPartThatWillBeMultiline(node, node.Initializer);

        _ = context.PlaceHeaderBoundary(
            node.NewKeyword,
            node.ArgumentList,
            context.GetBaseline(node.ArgumentList)
        );

        _ = context.ReformatInitializerPlacement(node, node.Initializer, indent, initializerMultiline);
    }

    protected override bool WillBeMultiline(
        ImplicitObjectCreationExpressionSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.IsMultilineByDirectParts(node, includeWidth)
        || context.WillBeMultiline(node.ArgumentList, includeWidth)
        || (
            node.Initializer is { } initializer
            && context.WillBeMultiline(initializer, includeWidth)
        );

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ImplicitObjectCreationExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            child switch
            {
                _
                    when
                        child.Is(parent.ArgumentList)
                        && context.IsLineLeading(child)
                    => (
                        context.GetLineLeadingToken(parent.NewKeyword),
                        1u
                    ),

                _ when child.AsNode() is InitializerExpressionSyntax => (parent, 0u),
                _ => context.GetDefaultChildBaseline(parent, child)
            }
        );

    private static InlineSeparator? InlineSeparatorFor(
        ImplicitObjectCreationExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.NewKeyword) => InlineSeparator.None,
            _ when left.Is(node.ArgumentList) => InlineSeparator.Space,
            _ => null
        };
}
