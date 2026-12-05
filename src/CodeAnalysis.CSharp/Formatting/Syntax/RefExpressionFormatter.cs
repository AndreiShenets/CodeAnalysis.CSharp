using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Joins a whitespace-only break between the operator and its operand with one space; protective trivia keeps
/// the operand on its own line at the ref expression's baseline + 1 with structural gaps removed. No
/// width-driven break is selected. The containing owner places the node; both parts keep their interiors.
/// </summary>
/// <example>At baseline 2 with default options:
/// <code>
/// // Before:
///         ref int x = ref
///             r;
/// // After (Changed = true):
///         ref int x = ref r;
/// // Before:
///         return ref // keep
///         r;
/// // After (Changed = true; the comment protects the separation):
///         return ref // keep
///             r;
/// </code></example>
internal sealed class RefExpressionFormatter : SyntaxFormatter<RefExpressionSyntax>
{
    internal static RefExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(RefExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    private static InlineSeparator? InlineSeparatorFor(
        RefExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.RefKeyword) => InlineSeparator.Space,
            _ => null
        };

    protected override void Join(RefExpressionSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.RefKeyword, node.Expression, InlineSeparator.Space);

    protected override void ReformatLayout(RefExpressionSyntax node, FormatContext context) =>
        _ = context.ReformatUnaryOperandBoundary(
            node.RefKeyword,
            node.Expression,
            context.GetBaseline(node)
        );

    protected override bool WillBeMultiline(RefExpressionSyntax node, FormatContext context, bool includeWidth) =>
        context.StaysSeparated(node.RefKeyword, node.Expression)
        || context.WillBeMultiline(node.Expression, includeWidth);
}
