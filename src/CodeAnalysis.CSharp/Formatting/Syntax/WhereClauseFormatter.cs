using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of where clause syntax.</summary>
/// <example>With max_line_length = 30, at baseline 3:
/// <code>
/// // Before:
/// where item > 100000
/// // After:
/// where
///     item > 100000
/// </code></example>
internal sealed class WhereClauseFormatter : SyntaxFormatter<WhereClauseSyntax>
{
    internal static WhereClauseFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(WhereClauseSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.WhereKeyword) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(WhereClauseSyntax node, FormatContext context)
    {
        _ = context.PlaceKeywordOperand(node, node.WhereKeyword, node.Condition);
    }

    protected override bool WillBeMultiline(WhereClauseSyntax node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDefault(node, includeWidth) || context.WillBeMultiline(node.Condition, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        WhereClauseSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child) ?? context.GetQueryClauseChildBaseline(child);
}
