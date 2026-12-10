using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of parenthesized pattern syntax.</summary>
/// <example>At baseline 3 with default options:
/// <code>
/// // Before:
///             not (&gt; 0 and &lt; 10 and not 3 and not 7)
/// // After (the binary pattern then chops through its own visit):
///             not (
///                 &gt; 0
///                 and &lt; 10
///                 and not 3
///                 and not 7
///             )
/// // Before and after (unchanged):
///             not (&gt; 0 and &lt; 10)
/// </code></example>
internal sealed class ParenthesizedPatternFormatter : SyntaxFormatter<ParenthesizedPatternSyntax>
{
    internal static ParenthesizedPatternFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ParenthesizedPatternSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                    _ when left.Is(node.Pattern) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void ReformatLayout(ParenthesizedPatternSyntax node, FormatContext context)
    {
        if (!WillBeMultiline(node, context, includeWidth: true))
        {
            return;
        }

        uint indentCount = context.GetBaseline(node);

        bool alignBareProperty =
            context.Options.DotnetFormatCompatibility
            && PropertyPatternClauseFormatter.StartsWithBarePropertyPattern(node.Pattern);

        _ = context.ReformatBoundary(
            node.OpenParenToken,
            node.Pattern,
            BoundaryLayout.Attached(
                alignBareProperty ? indentCount : indentCount + 1,
                breakRequired: true
            )
        );

        _ = context.ReformatBoundary(
            node.Pattern,
            node.CloseParenToken,
            BoundaryLayout.Attached(indentCount, breakRequired: true)
                .WithCommentIndent(indentCount + 1)
        );
    }

    protected override bool WillBeMultiline(
        ParenthesizedPatternSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.IsMultilineByDefault(node, includeWidth)
        || context.WillBeMultiline(node.Pattern, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ParenthesizedPatternSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child == parent.CloseParenToken
        || (
            context.Options.DotnetFormatCompatibility
            && child.Is(parent.Pattern)
            && context.IsLineLeading(child)
            && PropertyPatternClauseFormatter.IsBarePropertyPattern(parent.Pattern)
        )
            ? (parent, 0u)
            : context.GetDefaultChildBaseline(parent, child);
}
