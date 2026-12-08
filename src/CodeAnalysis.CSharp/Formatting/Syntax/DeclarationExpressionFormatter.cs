using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="DeclarationExpressionSyntax"/>.</summary>
/// <example>At baseline 2 with default options:
/// <code>
/// // Before:
///         M(out int
///             result);
/// // After:
///         M(out int result);
/// // Before:
///         var // keep
///         (a, b) = (1, 2);
/// // After (Changed = true; the comment protects the separation):
///         var // keep
///             (a, b) = (1, 2);
/// </code></example>
internal sealed class DeclarationExpressionFormatter : SyntaxFormatter<DeclarationExpressionSyntax>
{
    internal static DeclarationExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(DeclarationExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    protected override void Join(DeclarationExpressionSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.Type, node.Designation, InlineSeparator.Space);

    protected override void ReformatLayout(DeclarationExpressionSyntax node, FormatContext context) =>
        _ = context.ReformatUnaryOperandBoundary(
            node.Type,
            node.Designation,
            context.GetBaseline(node)
        );

    protected override bool WillBeMultiline(
        DeclarationExpressionSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.StaysSeparated(node.Type, node.Designation)
        || context.WillBeMultiline(node.Type, includeWidth)
        || context.WillBeMultiline(node.Designation, includeWidth);

    private static InlineSeparator? InlineSeparatorFor(
        DeclarationExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Type) => InlineSeparator.Space,
            _ => null
        };
}
