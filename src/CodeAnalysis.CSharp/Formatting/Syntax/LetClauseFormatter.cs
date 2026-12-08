using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of let clause syntax.</summary>
/// <example>At default options, with the clause at baseline 3:
/// <code>
/// // Before:
/// let doubled
///     =
///         item * 2
/// let text = @"first
/// second"
/// // After:
/// let doubled =
///     item * 2
/// let text =
///     @"first
/// second"
/// </code>
/// <c>let doubled</c> above <c>= item * 2</c> one level in is unchanged.
/// </example>
internal sealed class LetClauseFormatter : SyntaxFormatter<LetClauseSyntax>
{
    internal static LetClauseFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(LetClauseSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.LetKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.Identifier) => InlineSeparator.Space,
                    _ when left.Is(node.EqualsToken) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(LetClauseSyntax node, FormatContext context)
    {
        if (!context.OnSameLine(node.Identifier, node.EqualsToken)
            && !context.OnSameLine(node.EqualsToken, node.Expression)
            && !context.JoinWhitespaceOnly(node.Identifier, node.EqualsToken, InlineSeparator.Space)
        )
        {
            _ = context.JoinWhitespaceOnly(node.EqualsToken, node.Expression, InlineSeparator.Space);
        }
    }

    protected override void ReformatLayout(LetClauseSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);

        _ = context.ReformatBoundaries(
            [
                node.LetKeyword,
                node.Identifier,
                node.EqualsToken
            ],
            BoundaryLayout.Structural(indentCount + 1, breakRequired: false)
        );

        bool equalsLeading = context.IsLeading(node.EqualsToken);

        bool valueBreakRequired =
            !equalsLeading
            && (
                context.WillBeMultiline(node.Expression)
                || context.IsMaxLineLengthExceeded(node.LetKeyword)
            );

        _ = context.ReformatBoundary(
            node.EqualsToken,
            node.Expression,
            BoundaryLayout.Structural(
                indentCount + (equalsLeading ? 2u : 1u),
                valueBreakRequired
            )
        );
    }

    protected override bool WillBeMultiline(LetClauseSyntax node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDefault(node, includeWidth)
        || context.WillBeMultiline(node.Expression, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        LetClauseSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? context.GetQueryClauseChildBaseline(child);
}
