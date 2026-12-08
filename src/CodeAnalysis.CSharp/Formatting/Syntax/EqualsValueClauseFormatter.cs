using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="EqualsValueClauseSyntax"/>.</summary>
/// <example>
/// <code>
/// // Before:
/// int Value
///     =
///         1;
/// // After:
/// int Value =
///         1;
/// // Before and after (unchanged: the value follows the equals):
/// int Value
///     = 1;
/// </code></example>
internal sealed class EqualsValueClauseFormatter : SyntaxFormatter<EqualsValueClauseSyntax>
{
    internal static EqualsValueClauseFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(EqualsValueClauseSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    /// <summary>A leading <c>=</c> joins its value.</summary>
    protected override void Join(EqualsValueClauseSyntax node, FormatContext context)
    {
        if (context.IsLeading(node))
        {
            _ = context.JoinWhitespaceOnly(node.EqualsToken, node.Value, InlineSeparator.Space);
        }
    }

    protected override void ReformatLayout(EqualsValueClauseSyntax node, FormatContext context)
    {
        bool leadingEquals = context.IsLeading(node);
        uint indent = context.GetBaseline(node) + 1;

        bool valueMultiline =
            !leadingEquals
            && context.WillBeMultiline(node.Value);

        _ = context.ReformatBoundary(
            node.EqualsToken,
            node.Value,
            BoundaryLayout.Structural(indent, breakRequired: false)
        );

        if (!leadingEquals
            && (
                !context.OnSameLine(node.EqualsToken, node.Value)
                || valueMultiline
                || ExceedsWidth(node, context)
            )
        )
        {
            _ = context.ReformatBoundary(
                node.EqualsToken,
                node.Value,
                BoundaryLayout.Structural(indent, breakRequired: true)
            );
        }
    }

    protected override bool WillBeMultiline(EqualsValueClauseSyntax node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDirectParts(node, includeWidth)
        || (
            includeWidth
            && !context.IsLeading(node)
            && ExceedsWidth(node, context)
        );

    private static bool ExceedsWidth(EqualsValueClauseSyntax node, FormatContext context) =>
        context.IsMaxLineLengthExceeded(node.EqualsToken);

    private static InlineSeparator? InlineSeparatorFor(
        EqualsValueClauseSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.EqualsToken) => InlineSeparator.Space,
            _ => null
        };
}
