using System.Collections.Generic;
using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of order by clause syntax.</summary>
/// <example>At default options, with the clause at baseline 3:
/// <code>
/// // Before:
/// orderby item % 2, item % 3,
///     item descending
/// // After:
/// orderby
///     item % 2,
///     item % 3,
///     item descending
/// </code>
/// <c>orderby item % 2, item descending</c> is unchanged.
/// </example>
internal sealed class OrderByClauseFormatter : SyntaxFormatter<OrderByClauseSyntax>
{
    internal static OrderByClauseFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(OrderByClauseSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.OrderByKeyword) => InlineSeparator.Space,
                    _ when left.IsIn(node.Orderings) => InlineSeparator.None,
                    _ when left.IsSeparatorOf(node.Orderings) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(OrderByClauseSyntax node, FormatContext context) =>
        context.JoinListCommas(node.Orderings);

    protected override void ReformatLayout(OrderByClauseSyntax node, FormatContext context)
    {
        if (node.Orderings.Count == 0 || !WillChop(node, context, includeWidth: true))
        {
            return;
        }

        uint indentCount = context.GetBaseline(node) + 1;
        SyntaxNodeOrToken previous = node.OrderByKeyword;

        foreach (SyntaxNodeOrToken part in node.Orderings.GetWithSeparators())
        {
            _ = context.ReformatBoundary(previous, part, BoundaryLayout.Structural(indentCount, breakRequired: part.IsNode));
            previous = part;
        }
    }

    protected override bool WillBeMultiline(OrderByClauseSyntax node, FormatContext context, bool includeWidth) =>
        WillChop(node, context, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        OrderByClauseSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            child.Kind() is SyntaxKind.AscendingOrdering or SyntaxKind.DescendingOrdering or SyntaxKind.CommaToken
            && context.IsLineLeading(child)
                ? (context.GetLineLeadingToken(parent.OrderByKeyword), 1u)
                : context.GetQueryClauseChildBaseline(child)
        );

    private const uint ChopTextLimit = 50;

    private static bool WillChop(OrderByClauseSyntax node, FormatContext context, bool includeWidth)
    {
        if (HasListBreak(node, context)
            || context.IsSyntaxWidthExceeded(node.GetFirstToken(), node.GetLastToken(), ChopTextLimit)
        )
        {
            return true;
        }

        bool orderingMultiline = node.Orderings.Any(ordering => context.WillBeMultiline(ordering, includeWidth));

        return (orderingMultiline && node.Orderings.Count > 1)
            || (
                includeWidth
                && (
                    context.IsMultiline(node) && !orderingMultiline
                        ? context.IsJoinedMaxLineLengthExceeded(node.OrderByKeyword, node.GetLastToken())
                        : context.IsMaxLineLengthExceeded(node.OrderByKeyword)
                )
            );
    }

    private static bool HasListBreak(OrderByClauseSyntax node, FormatContext context)
    {
        SyntaxNodeOrToken previous = node.OrderByKeyword;

        foreach (SyntaxNodeOrToken part in node.Orderings.GetWithSeparators())
        {
            if (!context.OnSameLine(previous, part))
            {
                return true;
            }

            previous = part;
        }

        return false;
    }
}
