using System.Collections.Generic;
using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of query body syntax.</summary>
/// <example>At default options, with the body at baseline 3:
/// <code>
/// // Before:
/// from item in items
/// where item > 0 orderby item
///
///         select item;
/// // After:
/// from item in items
/// where item > 0
/// orderby item
/// select item;
/// </code>
/// <c>from item in items select item</c> is unchanged: its single-line body does not lead its line.
/// </example>
internal sealed class QueryBodyFormatter : SyntaxFormatter<QueryBodySyntax>
{
    internal static QueryBodyFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(QueryBodySyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.SelectOrGroup) => InlineSeparator.Space,
                    _ when left.IsIn(node.Clauses) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(QueryBodySyntax node, FormatContext context)
    {
        if (!context.IsLeading(node) && !WillBeMultiline(node, context, includeWidth: true))
        {
            return;
        }

        _ = context.ReformatBoundaries(
            GetParts(node),
            BoundaryLayout.Structural(context.GetBaseline(node), breakRequired: true)
        );
    }

    protected override bool WillBeMultiline(QueryBodySyntax node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDefault(node, includeWidth)
        || node.Continuation is not null
        || GetParts(node).Any(part => context.WillBeMultiline(part, includeWidth));

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        QueryBodySyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child) ?? (parent, 0u);

    internal static int CountParts(QueryBodySyntax node) =>
        node.Clauses.Count
        + 1
        + (node.Continuation is null ? 0 : 1);

    private static IEnumerable<SyntaxNode> GetParts(QueryBodySyntax node)
    {
        foreach (QueryClauseSyntax clause in node.Clauses)
        {
            yield return clause;
        }

        yield return node.SelectOrGroup;

        if (node.Continuation is { } continuation)
        {
            yield return continuation;
        }
    }
}
