using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Joins a whitespace-only <c>await</c>/operand break with one space. Protective trivia keeps the operand
/// separated, starting at the await's baseline + 1 with structural gaps removed. An inline operand keeps
/// its spacing and inherits the await's baseline, adding no level. No width-driven break is selected:
/// <c>await</c> leads its operand. The containing owner places <c>await</c>; the operand keeps its interior.
/// </summary>
/// <example>At baseline 2 with default options:
/// <code>
/// // Before:
///         await
///
///                 t;
/// // After:
///         await t;
/// // Before:
///         return await // value
///         t;
/// // After (the comment protects the separation):
///         return await // value
///             t;
/// </code></example>
internal sealed class AwaitExpressionFormatter : SyntaxFormatter<AwaitExpressionSyntax>
{
    internal static AwaitExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(AwaitExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    private static InlineSeparator? InlineSeparatorFor(
        AwaitExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.AwaitKeyword) => InlineSeparator.Space,
            _ => null
        };

    protected override void Join(AwaitExpressionSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.AwaitKeyword, node.Expression, InlineSeparator.Space);

    protected override void ReformatLayout(AwaitExpressionSyntax node, FormatContext context) =>
        _ = context.ReformatUnaryOperandBoundary(
            node.AwaitKeyword,
            node.Expression,
            context.GetBaseline(node)
        );

    protected override bool WillBeMultiline(AwaitExpressionSyntax node, FormatContext context, bool includeWidth) =>
        context.StaysSeparated(node.AwaitKeyword, node.Expression)
        || context.WillBeMultiline(node.Expression, includeWidth);
}
