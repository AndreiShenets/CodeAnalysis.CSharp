using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of group clause syntax.</summary>
/// <example>At default options, with the clause at baseline 3:
/// <code>
/// // Before:
/// group item by new
/// {
///     Value = item
/// }
/// // After (the anonymous object reindents itself):
/// group item
///     by
///         new
///         {
///             Value = item
///         }
/// </code>
/// <c>group item by new { Value = item }</c> is unchanged.
/// </example>
internal sealed class GroupClauseFormatter
    : SyntaxFormatter<GroupClauseSyntax>
{
    internal static GroupClauseFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(GroupClauseSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.GroupKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.GroupExpression) => InlineSeparator.Space,
                    _ when left.Is(node.ByKeyword) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(GroupClauseSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);
        bool keyMultiline = context.IsOperandMultiline(node.ByKeyword, node.ByExpression);
        bool keyWillBeMultiline = context.WillBeMultiline(node.ByExpression);

        bool byBreakRequired =
            keyMultiline
            || context.WillBeMultiline(node.GroupExpression)
            || context.IsMaxLineLengthExceeded(node.GroupKeyword);

        _ = context.ReformatBoundary(
            node.GroupKeyword,
            node.GroupExpression,
            BoundaryLayout.Structural(indentCount + 1, breakRequired: false)
        );

        _ = context.ReformatBoundary(
            node.GroupExpression,
            node.ByKeyword,
            BoundaryLayout.Structural(indentCount + 1, byBreakRequired)
        );

        uint keyIndentCount =
            indentCount
            + (context.IsLeading(node.ByKeyword) ? 2u : 1u);

        bool keyStartsBelowBy =
            keyMultiline
            || (
                byBreakRequired
                && context.IsMaxLineLengthExceeded(node.ByKeyword)
                && keyWillBeMultiline
            );

        _ = context.ReformatBoundary(
            node.ByKeyword,
            node.ByExpression,
            BoundaryLayout.Structural(keyIndentCount, keyStartsBelowBy)
        );
    }

    protected override bool WillBeMultiline(GroupClauseSyntax node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDefault(node, includeWidth)
        || context.WillBeMultiline(node.GroupExpression, includeWidth)
        || context.WillBeMultiline(node.ByExpression, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        GroupClauseSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            child == parent.ByKeyword
            && context.IsLineLeading(child)
                ? (parent, 1u)
                : context.GetQueryClauseChildBaseline(child)
        );
}
