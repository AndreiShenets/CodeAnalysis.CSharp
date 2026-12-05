using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Places a separated thrown value at the expression's baseline + 1 and removes structural gaps, as the throw
/// statement does; authored <c>throw</c>/value separation stays and nothing joins. No width-driven break is
/// selected. The containing owner places <c>throw</c>; the value keeps its interior.
/// </summary>
/// <example>At expression baseline 3 with default options:
/// <code>
/// // Before:
///             ?? throw
///
///                         new System.Exception();
/// // After (Changed = true):
///             ?? throw
///                 new System.Exception();
/// // Before and after (unchanged):
///             ?? throw new System.Exception();
/// </code></example>
internal sealed class ThrowExpressionFormatter : SyntaxFormatter<ThrowExpressionSyntax>
{
    internal static ThrowExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ThrowExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    private static InlineSeparator? InlineSeparatorFor(
        ThrowExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.ThrowKeyword) => InlineSeparator.Space,
            _ => null
        };

    protected override void ReformatLayout(ThrowExpressionSyntax node, FormatContext context) =>
        _ = context.ReformatBoundary(
            node.ThrowKeyword,
            node.Expression,
            BoundaryLayout.Structural(context.GetBaseline(node) + 1, breakRequired: false)
        );

    protected override bool WillBeMultiline(ThrowExpressionSyntax node, FormatContext context, bool includeWidth) =>
        !context.OnSameLine(node.ThrowKeyword, node.Expression)
        || context.WillBeMultiline(node.Expression, includeWidth);
}
