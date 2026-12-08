using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the attribute's only owned boundary, between its name and the argument-list opener, as an invocation.</summary>
/// <example>At attribute baseline 2 with default options:
/// <code>
/// // Before:
///         System.Obsolete
///             ("x")
/// // After (Changed = true):
///         System.Obsolete("x")
/// // Before:
///         System.Obsolete // keep
///         ("x")
/// // After (Changed = true; the comment keeps the opener on its own line):
///         System.Obsolete // keep
///             ("x")
/// </code></example>
internal sealed class AttributeFormatter : SyntaxFormatter<AttributeSyntax>
{
    internal static AttributeFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(AttributeSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        AttributeSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Name) => InlineSeparator.None,
            _ => null
        };

    protected override void Join(AttributeSyntax node, FormatContext context)
    {
        if (node.ArgumentList is { } list)
        {
            _ = context.JoinWhitespaceOnly(node.Name, list, InlineSeparator.None);
        }
    }

    protected override void ReformatLayout(AttributeSyntax node, FormatContext context)
    {
        if (node.ArgumentList is { } list
            && !context.OnSameLine(node.Name, list)
        )
        {
            _ = context.ReformatBoundary(
                node.Name,
                list,
                BoundaryLayout.Structural(context.GetBaseline(list), false)
            );
        }
    }

    protected override bool WillBeMultiline(AttributeSyntax node, FormatContext context, bool includeWidth) =>
        context.WillBeMultiline(node.Name, includeWidth)
        || (
            node.ArgumentList is { } list
            && (
                context.StaysSeparated(node.Name, list)
                || context.WillBeMultiline(list, includeWidth)
            )
        );

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        AttributeSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child == parent.ArgumentList
        && !context.IsLineLeading(child)
            ? (parent.Name, 0u)
            : context.GetDefaultChildBaseline(parent, child);
}
