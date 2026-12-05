using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of select clause syntax.</summary>
/// <example>At default options, with the clause at baseline 3:
/// <code>
/// // Before:
/// select new
/// {
///     Value = item
/// }
/// // After (the anonymous object reindents itself):
/// select
///     new
///     {
///         Value = item
///     }
/// </code></example>
internal sealed class SelectClauseFormatter : SyntaxFormatter<SelectClauseSyntax>
{
    internal static SelectClauseFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(SelectClauseSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.SelectKeyword) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(SelectClauseSyntax node, FormatContext context)
    {
        _ = context.PlaceKeywordOperand(node, node.SelectKeyword, node.Expression);
    }

    protected override bool WillBeMultiline(SelectClauseSyntax node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDefault(node, includeWidth) || context.WillBeMultiline(node.Expression, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        SelectClauseSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child) ?? context.GetQueryClauseChildBaseline(child);
}
