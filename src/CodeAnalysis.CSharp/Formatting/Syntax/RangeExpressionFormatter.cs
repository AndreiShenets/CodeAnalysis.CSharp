using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Joins whitespace-only breaks on both sides of <c>..</c> with no separator, or one space where joining would
/// lex differently (<c>.. .5</c>); protective trivia keeps the
/// following part on its own line at the range's baseline + 1 with structural gaps removed. Omitted operands
/// have no boundary. No width-driven break is selected. The containing owner places the range; the operands
/// keep their interiors.
/// </summary>
/// <example>At baseline 2 with default options:
/// <code>
/// // Before:
///         System.Range a = start
///             ..
///                 end;
/// // After (Changed = true):
///         System.Range a = start..end;
/// // Before:
///         return start // keep
///         ..end;
/// // After (Changed = true; the comment protects the separation):
///         return start // keep
///             ..end;
/// </code></example>
internal sealed class RangeExpressionFormatter : SyntaxFormatter<RangeExpressionSyntax>
{
    internal static RangeExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(RangeExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right, context)
        );

    private static InlineSeparator? InlineSeparatorFor(
        RangeExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right,
        FormatContext context
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.LeftOperand)
                => context.LastToken(left)
                    .SeparatorKeepingTokens(node.OperatorToken),

            _ when left.Is(node.OperatorToken)
                => node.OperatorToken.SeparatorKeepingTokens(context.FirstToken(right)),

            _ => null
        };

    protected override void Join(RangeExpressionSyntax node, FormatContext context)
    {
        if (node.LeftOperand is { } leftOperand)
        {
            _ = context.JoinWhitespaceOnly(
                leftOperand,
                node.OperatorToken,
                leftOperand.GetLastToken()
                    .SeparatorKeepingTokens(node.OperatorToken)
            );
        }

        if (node.RightOperand is { } rightOperand)
        {
            _ = context.JoinWhitespaceOnly(
                node.OperatorToken,
                rightOperand,
                node.OperatorToken.SeparatorKeepingTokens(rightOperand.GetFirstToken())
            );
        }
    }

    protected override void ReformatLayout(RangeExpressionSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);

        if (node.LeftOperand is { } leftOperand)
        {
            _ = context.ReformatUnaryOperandBoundary(
                leftOperand,
                node.OperatorToken,
                indentCount
            );
        }

        if (node.RightOperand is { } rightOperand)
        {
            _ = context.ReformatUnaryOperandBoundary(
                node.OperatorToken,
                rightOperand,
                indentCount
            );
        }
    }

    protected override bool WillBeMultiline(RangeExpressionSyntax node, FormatContext context, bool includeWidth) =>
        (
            node.LeftOperand is { } left
            && (
                context.StaysSeparated(left, node.OperatorToken)
                || context.WillBeMultiline(left, includeWidth)
            )
        )
        || (
            node.RightOperand is { } right
            && (
                context.StaysSeparated(node.OperatorToken, right)
                || context.WillBeMultiline(right, includeWidth)
            )
        );
}
