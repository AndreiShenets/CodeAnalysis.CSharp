using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="ImplicitStackAllocArrayCreationExpressionSyntax"/>.</summary>
/// <example>At baseline 2:
/// <code>
/// // Before:
///         stackalloc
///             [] { 1 }
///         stackalloc[ // keep
///             ] { 1 }
/// // After:
///         stackalloc[] { 1 }
///         stackalloc[ // keep
///         ] { 1 }
/// // Before and after (unchanged):
///         stackalloc [] { 1, 2 }
/// </code></example>
internal sealed class ImplicitStackAllocArrayCreationExpressionFormatter
    : SyntaxFormatter<ImplicitStackAllocArrayCreationExpressionSyntax>
{
    internal static ImplicitStackAllocArrayCreationExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(
        ImplicitStackAllocArrayCreationExpressionSyntax node,
        FormatContext context
    ) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    protected override void Join(ImplicitStackAllocArrayCreationExpressionSyntax node, FormatContext context)
    {
        _ = context.JoinWhitespaceOnly(node.StackAllocKeyword, node.OpenBracketToken, InlineSeparator.None);
        _ = context.JoinWhitespaceOnly(node.OpenBracketToken, node.CloseBracketToken, InlineSeparator.None);
    }

    protected override void ReformatLayout(ImplicitStackAllocArrayCreationExpressionSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        bool initializerMultiline =
            context.WillBeMultiline(node.Initializer)
            || context.HasHeaderPartThatWillBeMultiline(node, node.Initializer);

        _ = context.PlaceHeaderBoundary(node.StackAllocKeyword, node.OpenBracketToken, indent + 1);

        SyntaxToken previous = node.OpenBracketToken;

        _ = context.PlaceHeaderBoundary(
            previous,
            node.CloseBracketToken,
            indent,
            commentIndentCount: indent + 1
        );

        _ = context.ReformatInitializerPlacement(node, node.Initializer, indent, initializerMultiline);
    }

    protected override bool WillBeMultiline(
        ImplicitStackAllocArrayCreationExpressionSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.IsMultilineByDirectParts(node, includeWidth)
        || context.WillBeMultiline(node.Initializer, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ImplicitStackAllocArrayCreationExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            child switch
            {
                _ when child.AsNode() is InitializerExpressionSyntax => (parent, 0u),
                _ when child.Is(parent.CloseBracketToken) => (parent, 0u),
                _ => context.GetDefaultChildBaseline(parent, child)
            }
        );

    private static InlineSeparator? InlineSeparatorFor(
        ImplicitStackAllocArrayCreationExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.StackAllocKeyword) => InlineSeparator.None,
            _ when left.Is(node.OpenBracketToken) => InlineSeparator.None,
            _ when left.Is(node.CloseBracketToken) => InlineSeparator.Space,
            _ => null
        };
}
