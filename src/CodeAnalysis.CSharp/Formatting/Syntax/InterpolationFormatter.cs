using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Gives a multiline interpolation its canonical shape: the expression starts its own line at the string's
/// baseline + 1, an alignment comma trails the expression and its value starts its own line at the same
/// level, and <c>}</c> starts its own line at the string's baseline. Applies when the interpolation is
/// multiline or its expression or alignment value will be; removes structural gaps there. A format clause
/// runs up to <c>}</c>, so <c>}</c> then stays directly after the format text. Single-line interpolations
/// keep their layout; only their inline spacing is normalized, and no width-driven break is selected.
/// Literal text and the expression's interior stay unchanged.
/// </summary>
/// <example>At string baseline 3 with default options:
/// <code>
/// // Before:
///             $"Value {items.Where(x => x > 0).Select(x => x * 2).OrderBy(x => x).First(),10} end";
/// // After (the chain then expands through its own visit):
///             $"Value {
///                 items.Where(x => x > 0)
///                     .Select(x => x * 2)
///                     .OrderBy(x => x)
///                     .First(),
///                 10
///             } end";
/// // Before:
///             $"Value {items.Where(x => x > 0).Select(x => x * 2).OrderBy(x => x).First():N0} end";
/// // After:
///             $"Value {
///                 items.Where(x => x > 0)
///                     .Select(x => x * 2)
///                     .OrderBy(x => x)
///                     .First():N0} end";
/// // Before and after (unchanged):
///             $"Value {name,10} end";
/// </code></example>
internal sealed class InterpolationFormatter : SyntaxFormatter<InterpolationSyntax>
{
    internal static InterpolationFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(InterpolationSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        InterpolationSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.OpenBraceToken) => InlineSeparator.None,
            _ when left.Is(node.Expression) => InlineSeparator.None,
            _ when left.Is(node.AlignmentClause) => InlineSeparator.None,
            _ when left.Is(node.FormatClause) => InlineSeparator.None,
            _ => null
        };

    /// <summary>Joins the alignment comma to the expression.</summary>
    protected override void Join(InterpolationSyntax node, FormatContext context)
    {
        if (node.AlignmentClause is { } alignment)
        {
            _ = context.JoinWhitespaceOnly(node.Expression, alignment.CommaToken, InlineSeparator.None);
        }
    }

    protected override void ReformatLayout(InterpolationSyntax node, FormatContext context)
    {
        if (!WillBeMultiline(node, context, includeWidth: true))
        {
            return;
        }

        uint indentCount = context.GetBaseline(node);
        SyntaxNode last = node.Expression;

        _ = context.ReformatBoundary(
            node.OpenBraceToken,
            node.Expression,
            BoundaryLayout.Attached(indentCount + 1, breakRequired: true)
        );

        if (node.AlignmentClause is { } guardedAlignment)
        {
            _ = context.ReformatBoundary(
                node.Expression,
                guardedAlignment,
                BoundaryLayout.Attached(indentCount + 1, breakRequired: false)
            );

            _ = context.ReformatBoundary(
                guardedAlignment.CommaToken,
                guardedAlignment.Value,
                BoundaryLayout.Attached(indentCount + 1, breakRequired: true)
            );

            last = guardedAlignment.Value;
        }

        if (node.FormatClause is null)
        {
            _ = context.ReformatBoundary(
                last,
                node.CloseBraceToken,
                BoundaryLayout.Attached(indentCount, breakRequired: true)
                    .WithCommentIndent(indentCount + 1)
            );
        }
    }

    protected override bool WillBeMultiline(InterpolationSyntax node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDirectParts(node, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        InterpolationSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            child.Is(parent.CloseBraceToken)
                ? (parent, 0u)
                : context.GetDefaultChildBaseline(parent, child)
        );
}
