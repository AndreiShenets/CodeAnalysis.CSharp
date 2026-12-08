using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Joins a whitespace-only break between the operator and its operand with the operator separator (one space
/// only where joining would change the tokens); protective trivia keeps the operand on its own line at the
/// prefix unary expression's baseline + 1 with structural gaps removed. No width-driven break is selected.
/// The containing owner places the node; both parts keep their interiors.
/// </summary>
/// <example>At baseline 2 with default options:
/// <code>
/// // Before:
///         n = -
///             n;
/// // After (Changed = true):
///         n = -n;
/// // Before:
///         return * // keep
///         p;
/// // After (Changed = true; the comment protects the separation):
///         return * // keep
///             p;
/// </code></example>
internal sealed class PrefixUnaryExpressionFormatter : SyntaxFormatter<PrefixUnaryExpressionSyntax>
{
    internal static PrefixUnaryExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(PrefixUnaryExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        PrefixUnaryExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.OperatorToken) => GetOperatorSeparator(node),
            _ => null
        };

    protected override void Join(PrefixUnaryExpressionSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(
            node.OperatorToken,
            node.Operand,
            GetOperatorSeparator(node)
        );

    protected override void ReformatLayout(PrefixUnaryExpressionSyntax node, FormatContext context) =>
        _ = context.ReformatUnaryOperandBoundary(
            node.OperatorToken,
            node.Operand,
            context.GetBaseline(node)
        );

    protected override bool WillBeMultiline(
        PrefixUnaryExpressionSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.StaysSeparated(node.OperatorToken, node.Operand)
        || context.WillBeMultiline(node.Operand, includeWidth);

    private static InlineSeparator GetOperatorSeparator(PrefixUnaryExpressionSyntax node) =>
        node.OperatorToken.SeparatorKeepingTokens(node.Operand.GetFirstToken());
}
