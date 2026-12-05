using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Places the condition start relative to the clause baseline W.</summary>
/// <example>With clause level 3:
/// <code>
/// // Before:
///             when value &gt; 9
///                 || value &lt; 15
/// // After (the condition interior is unchanged):
///             when
///                 value &gt; 9
///                 || value &lt; 15
/// </code>
/// <c>when   a &gt; 99</c> is unchanged.
/// </example>
internal sealed class WhenClauseFormatter : SyntaxFormatter<WhenClauseSyntax>
{
    internal static WhenClauseFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(WhenClauseSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.WhenKeyword) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(WhenClauseSyntax node, FormatContext context) =>
        _ = context.ReformatBoundary(
            node.WhenKeyword,
            node.Condition,
            BoundaryLayout.Structural(
                context.GetBaseline(node) + 1,
                breakRequired: context.WillBeMultiline(node.Condition)
            )
        );

    protected override bool WillBeMultiline(WhenClauseSyntax node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDirectParts(node, includeWidth) || context.WillBeMultiline(node.Condition, includeWidth);
}
