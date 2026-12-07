using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of join clause syntax.</summary>
/// <example>With max_line_length = 50, at baseline 3:
/// <code>
/// // Before:
/// join order in orderHistory on customer + 1000 equals order + 100
/// // After:
/// join order in orderHistory
///     on customer + 1000
///         equals order + 100
/// </code>
/// At default width, <c>join pair in items on item equals pair into pairs</c> becomes
/// <c>join pair in items</c>, <c>on item equals pair</c> one level in, and <c>into pairs</c> at the clause
/// baseline.
/// </example>
internal sealed class JoinClauseFormatter
    : SyntaxFormatter<JoinClauseSyntax>
{
    internal static JoinClauseFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(JoinClauseSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.JoinKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.Identifier) => InlineSeparator.Space,
                    _ when left.Is(node.InKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.OnKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.LeftExpression) => InlineSeparator.Space,
                    _ when left.Is(node.EqualsKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.InExpression) => InlineSeparator.Space,
                    _ when left.Is(node.RightExpression) => InlineSeparator.Space,
                    _ when left.Is(node.Type) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(JoinClauseSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);
        bool sourceMultiline = context.IsOperandMultiline(node.InKeyword, node.InExpression);
        bool keyMultiline = context.IsOperandMultiline(node.EqualsKeyword, node.RightExpression);

        _ = context.ReformatBoundaries(
            node.Type is { } type
                ? [node.JoinKeyword, type, node.Identifier]
                : [node.JoinKeyword, node.Identifier],
            BoundaryLayout.Structural(indentCount + 1, breakRequired: false)
        );

        _ = context.ReformatBoundary(
            node.InExpression,
            node.OnKeyword,
            BoundaryLayout.Structural(indentCount + 1, breakRequired: true)
        );

        if (node.Into is { } into)
        {
            _ = context.ReformatBoundary(
                node.RightExpression,
                into,
                BoundaryLayout.Structural(indentCount, breakRequired: true)
            );
        }

        _ = context.ReformatBoundary(
            node.OnKeyword,
            node.LeftExpression,
            BoundaryLayout.Structural(indentCount + 2, breakRequired: false)
        );

        bool equalsBreakRequired =
            keyMultiline
            || context.IsMaxLineLengthExceeded(node.OnKeyword);

        _ = context.ReformatBoundary(
            node.LeftExpression,
            node.EqualsKeyword,
            BoundaryLayout.Structural(indentCount + 2, equalsBreakRequired)
        );

        uint keyIndentCount =
            indentCount
            + (context.IsLeading(node.EqualsKeyword) ? 3u : 2u);

        _ = context.ReformatBoundary(
            node.EqualsKeyword,
            node.RightExpression,
            BoundaryLayout.Structural(keyIndentCount, keyMultiline)
        );

        bool inBreakRequired =
            sourceMultiline
            || context.IsMaxLineLengthExceeded(node.JoinKeyword);

        _ = context.ReformatBoundary(
            node.Identifier,
            node.InKeyword,
            BoundaryLayout.Structural(indentCount + 1, inBreakRequired)
        );

        uint sourceIndentCount =
            indentCount
            + (context.IsLeading(node.InKeyword) ? 2u : 1u);

        _ = context.ReformatBoundary(
            node.InKeyword,
            node.InExpression,
            BoundaryLayout.Structural(sourceIndentCount, sourceMultiline)
        );
    }

    protected override bool WillBeMultiline(JoinClauseSyntax node, FormatContext context, bool includeWidth) =>
        true;

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        JoinClauseSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (child.Kind(), context.IsLineLeading(child)) switch
        {
            (SyntaxKind.JoinIntoClause, _) => (parent, 0u),

            (
                SyntaxKind.InKeyword or SyntaxKind.OnKeyword,
                true
            )
                => (parent, 1u),

            (SyntaxKind.EqualsKeyword, true) =>
                (
                    context.GetLineLeadingToken(parent.OnKeyword),
                    1u
                ),

            _ => context.GetQueryClauseChildBaseline(child)
        };
}
