using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="ObjectCreationExpressionSyntax"/>.</summary>
/// <example>At baseline 2:
/// <code>
/// // Before:
///         new
///
///             P(1) {
///             A = 2
///         }
/// // After:
///         new P(1)
///         {
///             A = 2
///         }
/// // Before and after (unchanged):
///         new // keep
///             P(1)
/// </code></example>
internal sealed class ObjectCreationExpressionFormatter : SyntaxFormatter<ObjectCreationExpressionSyntax>
{
    internal static ObjectCreationExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ObjectCreationExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    protected override void Join(ObjectCreationExpressionSyntax node, FormatContext context)
    {
        _ = context.JoinWhitespaceOnly(node.NewKeyword, node.Type, InlineSeparator.Space);

        if (node.ArgumentList is { } arguments)
        {
            _ = context.JoinWhitespaceOnly(
                node.Type.GetLastToken(),
                arguments,
                InlineSeparator.None
            );
        }
    }

    protected override void ReformatLayout(ObjectCreationExpressionSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        bool initializerMultiline =
            (
                node.Initializer is { } initializer
                && context.WillBeMultiline(initializer)
            )
            || context.HasHeaderPartThatWillBeMultiline(node, node.Initializer);

        uint argumentIndent =
            node.ArgumentList is { } list
                ? context.GetBaseline(list)
                : 0u;

        _ = context.PlaceHeaderBoundary(node.NewKeyword, node.Type, indent + 1);

        if (node.ArgumentList is { } arguments)
        {
            _ = context.PlaceHeaderBoundary(
                node.Type.GetLastToken(),
                arguments,
                argumentIndent
            );
        }

        _ = context.ReformatInitializerPlacement(node, node.Initializer, indent, initializerMultiline);
    }

    protected override bool WillBeMultiline(
        ObjectCreationExpressionSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.IsMultilineByDirectParts(node, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ObjectCreationExpressionSyntax parent,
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
                        context.GetLineLeadingToken(GetJoinedHeaderEnd(parent, context)),
                        1u
                    ),

                _ when child.AsNode() is InitializerExpressionSyntax => (parent, 0u),
                _ => context.GetDefaultChildBaseline(parent, child)
            }
        );

    private static SyntaxToken GetJoinedHeaderEnd(ObjectCreationExpressionSyntax node, FormatContext context)
    {
        SyntaxToken first = node.Type.GetFirstToken();
        SyntaxToken last = node.Type.GetLastToken();

        return context.OnSameLine(first, last) ? first : last;
    }

    protected override (SyntaxNode Left, SyntaxNode Right)? GetWidthPriorityPair(
        ObjectCreationExpressionSyntax node,
        FormatContext context
    ) =>
        node.ArgumentList is { } arguments
            ? (node.Type, arguments)
            : null;

    private static InlineSeparator? InlineSeparatorFor(
        ObjectCreationExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.NewKeyword) => InlineSeparator.Space,
            _ when left.Is(node.ArgumentList) => InlineSeparator.Space,
            _ when right.Is(node.ArgumentList) => InlineSeparator.None,
            _ when right.Is(node.Initializer) => InlineSeparator.Space,
            _ => null
        };
}
