using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="ElementAccessExpressionSyntax"/>.</summary>
/// <example>At statement level 3:
/// <code>
/// // Before:
///             items
///                 [value]
///             items // keep
///             [value]
/// // After:
///             items[value]
///             items // keep
///                 [value]
/// </code></example>
internal sealed class ElementAccessExpressionFormatter : SyntaxFormatter<ElementAccessExpressionSyntax>
{
    internal static ElementAccessExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ElementAccessExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    protected override void Join(ElementAccessExpressionSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.Expression, node.ArgumentList, InlineSeparator.None);

    protected override void ReformatLayout(ElementAccessExpressionSyntax node, FormatContext context)
    {
        if (context.OnSameLine(node.Expression, node.ArgumentList))
        {
            return;
        }

        _ = context.ReformatBoundary(
            node.Expression,
            node.ArgumentList,
            BoundaryLayout.Structural(
                context.GetBaseline(node.ArgumentList),
                breakRequired: false
            )
        );
    }

    protected override bool WillBeMultiline(
        ElementAccessExpressionSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        AccessAndCreationQueries.WillAccessBeMultiline(context, node, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ElementAccessExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Is(parent.ArgumentList)
            ? (
                context.GetLineLeadingToken(parent.Expression.GetLastToken()),
                context.IsLineLeading(child) ? 1u : 0u
            )
            : context.GetDefaultChildBaseline(parent, child);

    private static InlineSeparator? InlineSeparatorFor(
        ElementAccessExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Expression) => InlineSeparator.None,
            _ => null
        };
}
