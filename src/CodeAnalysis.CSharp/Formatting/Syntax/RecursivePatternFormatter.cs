using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of recursive pattern syntax.</summary>
/// <example>At baseline 3 with four-space indentation:
/// <code>
/// // Before:
///             Point
///             (1, _)
///             { Y: 2 }
///
///             point
/// // After:
///             Point(1, _) { Y: 2 }
///                 point
/// // Before and after (unchanged: the comment protects the break):
///             Point // keep
///                 { X: 4 }
/// </code></example>
internal sealed class RecursivePatternFormatter : SyntaxFormatter<RecursivePatternSyntax>
{
    internal static RecursivePatternFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(RecursivePatternSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.PositionalPatternClause) => InlineSeparator.Space,
                    _ when left.Is(node.PropertyPatternClause) => InlineSeparator.Space,
                    _ when right.Is(node.PropertyPatternClause) => InlineSeparator.Space,
                    _ when right.Is(node.PositionalPatternClause) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void Join(RecursivePatternSyntax node, FormatContext context)
    {
        if (node.Type is { } type
            && node.PositionalPatternClause is { } positional
        )
        {
            _ = context.JoinWhitespaceOnly(type, positional, InlineSeparator.None);
        }

        if (node.PropertyPatternClause is { } property
            && GetPartBefore(node, property) is { } beforeProperty
        )
        {
            _ = context.JoinWhitespaceOnly(beforeProperty, property, InlineSeparator.Space);
        }
    }

    protected override void ReformatLayout(RecursivePatternSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);
        BoundaryLayout layout = BoundaryLayout.Structural(indentCount + 1, breakRequired: false);

        if (node.Type is { } type
            && node.PositionalPatternClause is { } positional
        )
        {
            _ = context.ReformatBoundary(type, positional, layout);
        }

        if (node.PropertyPatternClause is { } property
            && GetPartBefore(node, property) is { } beforeProperty
        )
        {
            bool breakBeforeProperty =
                context.Options.DotnetFormatCompatibility
                && context.WillBeMultiline(property, includeWidth: true);

            uint propertyIndent =
                context.Options.DotnetFormatCompatibility
                && (
                    breakBeforeProperty
                    || !context.OnSameLine(beforeProperty, property)
                )
                    ?
                        node.Parent
                            is IsPatternExpressionSyntax
                            or CasePatternSwitchLabelSyntax
                            ? context.GetBaseline(node.Parent)
                            : indentCount
                    : indentCount + 1;

            _ = context.ReformatBoundary(
                beforeProperty,
                property,
                BoundaryLayout.Structural(propertyIndent, breakRequired: breakBeforeProperty)
            );
        }

        if (node.Designation is { } designation
            && GetPartBefore(node, designation) is { } beforeDesignation
        )
        {
            _ = context.ReformatBoundary(beforeDesignation, designation, layout);
        }
    }

    protected override bool WillBeMultiline(RecursivePatternSyntax node, FormatContext context, bool includeWidth) =>
        (
            node.Type is { } type
            && context.WillBeMultiline(type, includeWidth)
        )
        || (
            node.PositionalPatternClause is { } positional
            && context.WillBeMultiline(positional, includeWidth)
        )
        || (
            node.PropertyPatternClause is { } property
            && context.WillBeMultiline(property, includeWidth)
        )
        || KeepsBreakBefore(node, node.PositionalPatternClause, context)
        || KeepsBreakBefore(node, node.PropertyPatternClause, context)
        || (
            node.Designation is { } designation
            && GetPartBefore(node, designation) is { } beforeDesignation
            && !context.OnSameLine(beforeDesignation, designation)
        );

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        RecursivePatternSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.Options.DotnetFormatCompatibility
        && child.Is(parent.PropertyPatternClause)
        && context.IsLineLeading(child)
            ?
                parent.Parent
                    is IsPatternExpressionSyntax
                    or CasePatternSwitchLabelSyntax
                    ? (parent.Parent, 0u)
                    : (parent, 0u)
            : context.GetDefaultChildBaseline(parent, child);

    private static bool KeepsBreakBefore(RecursivePatternSyntax node, SyntaxNode? clause, FormatContext context) =>
        clause is not null
        && GetPartBefore(node, clause) is { } previous
        && context.StaysSeparated(previous, clause);

    internal static SyntaxNode? GetPartBefore(RecursivePatternSyntax node, SyntaxNode child)
    {
        SyntaxNode? previous = null;

        foreach (SyntaxNode part in node.ChildNodes())
        {
            if (part == child)
            {
                return previous;
            }

            previous = part;
        }

        return null;
    }
}
