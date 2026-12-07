using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of query continuation syntax.</summary>
/// <example>At default options, with the continuation at baseline 3:
/// <code>
/// // Before:
/// group item by item
/// into
///
///             g select g;
/// // After:
/// group item by item
/// into
///     g
/// select g;
/// </code></example>
internal sealed class QueryContinuationFormatter
    : SyntaxFormatter<QueryContinuationSyntax>
{
    internal static QueryContinuationFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(QueryContinuationSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.IntoKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.Identifier) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(QueryContinuationSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);

        _ = context.ReformatBoundary(
            node.IntoKeyword,
            node.Identifier,
            BoundaryLayout.Structural(indentCount + 1, breakRequired: false)
        );

        _ = context.ReformatBoundary(
            node.Identifier,
            node.Body,
            BoundaryLayout.Structural(indentCount, breakRequired: true)
        );
    }

    protected override bool WillBeMultiline(QueryContinuationSyntax node, FormatContext context, bool includeWidth) =>
        true;

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        QueryContinuationSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            child == parent.Body
                ? (parent, 0u)
                : context.GetDefaultChildBaseline(parent, child)
        );
}
