using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Normalizes inline spacing inside an interpolation. When <c>asca_dotnet_format_compatibility</c> is enabled
/// (default), joins whitespace-only breaks at <c>{</c>, alignment <c>,</c>, and <c>}</c> so output matches
/// Roslyn's <c>dotnet format whitespace</c>, while aligning comment-guarded breaks. When disabled, gives a
/// multiline interpolation its canonical shape: the expression starts its own line at the string's baseline + 1,
/// an alignment comma trails the expression and its value starts its own line at the same level, and <c>}</c>
/// starts its own line at the string's baseline (unless a format clause runs up to <c>}</c>). Literal text and
/// the expression's interior stay unchanged.
/// </summary>
/// <example>At string baseline 3 with default options (<c>asca_dotnet_format_compatibility = true</c>):
/// <code>
/// // Before:
///             $"Value {
///                 name,
///                 10
///             } end";
/// // After:
///             $"Value {name,10} end";
/// // Before and after (unchanged):
///             $"Value { // keep
///                 name} end";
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

    /// <summary>
    /// Joins the alignment comma to the expression; under <c>asca_dotnet_format_compatibility</c>, also joins
    /// whitespace-only breaks at <c>{</c>, after alignment <c>,</c>, and before <c>}</c>.
    /// </summary>
    protected override void Join(InterpolationSyntax node, FormatContext context)
    {
        if (!context.Options.DotnetFormatCompatibility)
        {
            if (node.AlignmentClause is { } nonCompatAlignment)
            {
                _ = context.JoinWhitespaceOnly(node.Expression, nonCompatAlignment.CommaToken, InlineSeparator.None);
            }

            return;
        }

        SyntaxNode last = node.Expression;

        _ = context.JoinWhitespaceOnly(node.OpenBraceToken, node.Expression, InlineSeparator.None);

        if (node.AlignmentClause is { } alignment)
        {
            _ = context.JoinWhitespaceOnly(node.Expression, alignment.CommaToken, InlineSeparator.None);
            _ = context.JoinWhitespaceOnly(alignment.CommaToken, alignment.Value, InlineSeparator.None);
            last = alignment.Value;
        }

        if (node.FormatClause is null)
        {
            _ = context.JoinWhitespaceOnly(last, node.CloseBraceToken, InlineSeparator.None);
        }
    }

    protected override void ReformatLayout(InterpolationSyntax node, FormatContext context)
    {
        if (!WillBeMultiline(node, context, includeWidth: true))
        {
            return;
        }

        uint indentCount = context.GetBaseline(node);
        bool breakRequired = !context.Options.DotnetFormatCompatibility;
        SyntaxNode last = node.Expression;

        _ = context.ReformatBoundary(
            node.OpenBraceToken,
            node.Expression,
            BoundaryLayout.Attached(indentCount + 1, breakRequired)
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
                BoundaryLayout.Attached(indentCount + 1, breakRequired)
            );

            last = guardedAlignment.Value;
        }

        if (node.FormatClause is null)
        {
            _ = context.ReformatBoundary(
                last,
                node.CloseBraceToken,
                BoundaryLayout.Attached(indentCount, breakRequired)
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
