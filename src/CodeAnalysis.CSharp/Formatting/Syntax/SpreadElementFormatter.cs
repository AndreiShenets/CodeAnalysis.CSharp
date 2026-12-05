using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="SpreadElementSyntax"/>.</summary>
/// <example>At baseline 3 with default options:
/// <code>
/// // Before:
///             ..items
/// // After:
///             .. items
/// // Before:
///             ..
///
///                 items
/// // After:
///             .. items
/// // Before:
///             .. // keep
///
///             items
/// // After (the comment protects the separation):
///             .. // keep
///                 items
/// // Before and after (unchanged):
///             ..   items
/// </code></example>
internal sealed class SpreadElementFormatter : SyntaxFormatter<SpreadElementSyntax>
{
    internal static SpreadElementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(SpreadElementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    protected override void Join(SpreadElementSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.OperatorToken, node.Expression, InlineSeparator.Space);

    protected override void ReformatLayout(SpreadElementSyntax node, FormatContext context) =>
        _ = context.ReformatUnaryOperandBoundary(
            node.OperatorToken,
            node.Expression,
            context.GetBaseline(node)
        );

    protected override bool WillBeMultiline(SpreadElementSyntax node, FormatContext context, bool includeWidth) =>
        context.StaysSeparated(node.OperatorToken, node.Expression)
        || context.WillBeMultiline(node.Expression, includeWidth);

    private static InlineSeparator? InlineSeparatorFor(
        SpreadElementSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.OperatorToken) => InlineSeparator.Space,
            _ => null
        };
}
