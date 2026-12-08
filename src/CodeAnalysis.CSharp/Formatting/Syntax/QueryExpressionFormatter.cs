using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of query expression syntax.</summary>
/// <example>At default options, with the query starting at baseline 3:
/// <code>
/// // Before:
/// var positive =
///     from item in items where item > 0 select item;
/// var all = from item in items select item;
/// // After (the body then chops its own clauses):
/// var positive =
///     from item in items
///     where item > 0 select item;
/// var all = from item in items select item;
/// </code>
/// After <c>return</c> the body starts at the statement baseline + 1:
/// <code>
/// return from item in items
///     where item > 0 select item;
/// </code></example>
internal sealed class QueryExpressionFormatter : SyntaxFormatter<QueryExpressionSyntax>
{
    internal static QueryExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(QueryExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.FromClause) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(QueryExpressionSyntax node, FormatContext context)
    {
        if (!WillChop(node, context, includeWidth: true))
        {
            return;
        }

        uint indentCount = context.GetBaseline(node) + (context.IsLeading(node) ? 0u : 1u);

        _ = context.ReformatBoundary(
            node.FromClause,
            node.Body,
            BoundaryLayout.Structural(indentCount, breakRequired: true)
        );
    }

    protected override bool WillBeMultiline(QueryExpressionSyntax node, FormatContext context, bool includeWidth) =>
        WillChop(node, context, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        QueryExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            child == parent.Body
            && context.IsLineLeading(child)
                ? (parent, context.IsLineLeading(parent) ? 0u : 1u)
                : context.GetDefaultChildBaseline(parent, child)
        );

    private const int ChopClauseLimit = 2;
    private const uint ChopTextLimit = 50;

    private static bool WillChop(QueryExpressionSyntax node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDefault(node, includeWidth)
        || 1 + QueryBodyFormatter.CountParts(node.Body) > ChopClauseLimit
        || context.WillBeMultiline(node.FromClause, includeWidth)
        || context.WillBeMultiline(node.Body, includeWidth)
        || context.IsSyntaxWidthExceeded(
            node.GetFirstToken(),
            node.GetLastToken(),
            ChopTextLimit
        )
        || (
            includeWidth
            && context.IsMaxLineLengthExceeded(node.GetFirstToken())
        );
}
