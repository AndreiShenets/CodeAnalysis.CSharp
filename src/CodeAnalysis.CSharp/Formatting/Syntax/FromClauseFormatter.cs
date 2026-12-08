using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of from clause syntax.</summary>
/// <example>At default options, with the clause at baseline 3:
/// <code>
/// // Before:
/// from character in @"first
/// second"
/// // After:
/// from character
///     in
///         @"first
/// second"
/// </code>
/// <c>from item</c> above <c>in items</c> one level in is unchanged.
/// </example>
internal sealed class FromClauseFormatter : SyntaxFormatter<FromClauseSyntax>
{
    internal static FromClauseFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(FromClauseSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.FromKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.Identifier) => InlineSeparator.Space,
                    _ when left.Is(node.InKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.Type) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(FromClauseSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);
        bool sourceMultiline = context.IsOperandMultiline(node.InKeyword, node.Expression);

        _ = context.ReformatBoundaries(
            node.Type is { } type
                ? [node.FromKeyword, type, node.Identifier]
                : [node.FromKeyword, node.Identifier],
            BoundaryLayout.Structural(indentCount + 1, breakRequired: false)
        );

        bool inBreakRequired =
            sourceMultiline
            || context.IsMaxLineLengthExceeded(node.FromKeyword);

        bool inChanged =
            context.ReformatBoundary(
                node.Identifier,
                node.InKeyword,
                BoundaryLayout.Structural(indentCount + 1, inBreakRequired)
            );

        bool inLeading = context.IsLeading(node.InKeyword);

        bool sourceBreaks =
            sourceMultiline
            || (
                inChanged
                && inLeading
                && context.IsMaxLineLengthExceeded(node.InKeyword)
            );

        _ = context.ReformatBoundary(
            node.InKeyword,
            node.Expression,
            BoundaryLayout.Structural(
                indentCount + (inLeading ? 2u : 1u),
                sourceBreaks
            )
        );
    }

    protected override bool WillBeMultiline(FromClauseSyntax node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDefault(node, includeWidth)
        || context.WillBeMultiline(node.Expression, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        FromClauseSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            child == parent.InKeyword
            && context.IsLineLeading(child)
                ? (parent, 1u)
                : context.GetQueryClauseChildBaseline(child)
        );
}
