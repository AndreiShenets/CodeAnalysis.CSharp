using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of slice pattern syntax.</summary>
/// <example>At baseline 2 with default options:
/// <code>
/// // Before:
///         bool a = items is [1, ..
///             var rest];
/// // After:
///         bool a = items is [1, .. var rest];
/// </code></example>
internal sealed class SlicePatternFormatter : SyntaxFormatter<SlicePatternSyntax>
{
    internal static SlicePatternFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(SlicePatternSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.DotDotToken) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(SlicePatternSyntax node, FormatContext context)
    {
        if (node.Pattern is { } pattern)
        {
            _ = context.JoinWhitespaceOnly(node.DotDotToken, pattern, InlineSeparator.Space);
        }
    }

    protected override void ReformatLayout(SlicePatternSyntax node, FormatContext context)
    {
        if (node.Pattern is not { } pattern)
        {
            return;
        }

        _ = context.ReformatUnaryOperandBoundary(
            node.DotDotToken,
            pattern,
            context.GetBaseline(node)
        );
    }

    protected override bool WillBeMultiline(SlicePatternSyntax node, FormatContext context, bool includeWidth) =>
        node.Pattern is { } pattern
        && (context.StaysSeparated(node.DotDotToken, pattern) || context.WillBeMultiline(pattern, includeWidth));
}
