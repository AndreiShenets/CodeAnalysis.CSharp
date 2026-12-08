using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Gives multiline parentheses their canonical shape: the expression starts its own line at the
/// parentheses' baseline + 1 and <c>)</c> starts its own line at the baseline. Applies when the
/// expression is or will be multiline, or an authored break separates either parenthesis; removes
/// structural gaps there, and standalone comments before <c>)</c> use baseline + 1. Compact parentheses
/// stay unchanged; no width-driven break is selected. The containing owner places <c>(</c>; the
/// expression keeps its interior, including binary operators.
/// </summary>
/// <example>At baseline 2 with default options:
/// <code>
/// // Before:
///         return (isA || isB || isC || isD);
/// // After (the binary then chops through its own visit):
///         return (
///             isA
///             || isB
///             || isC
///             || isD
///         );
/// // Before and after (unchanged):
///         return (isA || isB) &amp;&amp; isC;
/// </code></example>
internal sealed class ParenthesizedExpressionFormatter : SyntaxFormatter<ParenthesizedExpressionSyntax>
{
    internal static ParenthesizedExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ParenthesizedExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        ParenthesizedExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
            _ when left.Is(node.Expression) => InlineSeparator.None,
            _ => null
        };

    protected override void ReformatLayout(ParenthesizedExpressionSyntax node, FormatContext context)
    {
        if (!WillBeMultiline(node, context, includeWidth: true))
        {
            return;
        }

        uint indentCount = context.GetBaseline(node);

        _ = context.ReformatBoundary(
            node.OpenParenToken,
            node.Expression,
            BoundaryLayout.Attached(indentCount + 1, breakRequired: true)
        );

        _ = context.ReformatBoundary(
            node.Expression,
            node.CloseParenToken,
            BoundaryLayout.Attached(indentCount, breakRequired: true)
                .WithCommentIndent(indentCount + 1)
        );
    }

    protected override bool WillBeMultiline(
        ParenthesizedExpressionSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        !context.OnSameLine(node.OpenParenToken, node.Expression)
        || !context.OnSameLine(node.Expression, node.CloseParenToken)
        || context.WillBeMultiline(node.Expression, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ParenthesizedExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            child.Is(parent.CloseParenToken)
                ? (parent, 0u)
                : context.GetDefaultChildBaseline(parent, child)
        );
}
