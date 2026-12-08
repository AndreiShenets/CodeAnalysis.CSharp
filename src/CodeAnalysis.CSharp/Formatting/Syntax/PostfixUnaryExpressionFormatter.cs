using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Joins a whitespace-only break between the operand and its operator with no separator; protective trivia
/// keeps the operator on its own line at the expression's baseline + 1 with structural gaps removed. A <c>!</c>
/// that starts an access-chain hop (<c>!.</c>) belongs to the chain's layout and stays. No width-driven break
/// is selected. The containing owner places the node; the operand keeps its interior.
/// </summary>
/// <example>At baseline 2 with default options:
/// <code>
/// // Before:
///         n
///             ++;
/// // After (Changed = true):
///         n++;
/// // Before:
///         n // keep
///         --;
/// // After (Changed = true; the comment protects the separation):
///         n // keep
///             --;
/// // Before and after (unchanged: the chain places its hop):
///         items
///             !.Next;
/// </code></example>
internal sealed class PostfixUnaryExpressionFormatter : SyntaxFormatter<PostfixUnaryExpressionSyntax>
{
    internal static PostfixUnaryExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(PostfixUnaryExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        PostfixUnaryExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Operand) => InlineSeparator.None,
            _ => null
        };

    protected override void Join(PostfixUnaryExpressionSyntax node, FormatContext context)
    {
        if (!StartsAccessChainHop(node))
        {
            _ = context.JoinWhitespaceOnly(node.Operand, node.OperatorToken, InlineSeparator.None);
        }
    }

    protected override void ReformatLayout(PostfixUnaryExpressionSyntax node, FormatContext context)
    {
        if (!StartsAccessChainHop(node))
        {
            _ = context.ReformatUnaryOperandBoundary(
                node.Operand,
                node.OperatorToken,
                context.GetBaseline(node)
            );
        }
    }

    protected override bool WillBeMultiline(
        PostfixUnaryExpressionSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        (
            StartsAccessChainHop(node)
                ? context.IsMultilineByDefault(node, includeWidth)
                : context.StaysSeparated(node.Operand, node.OperatorToken)
        )
        || context.WillBeMultiline(node.Operand, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        PostfixUnaryExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    )
    {
        if (context.GetAttachedChildBaseline(parent, child) is { } attached)
        {
            return attached;
        }

        return
            child.IsKind(SyntaxKind.ExclamationToken)
            && context.IsLineLeading(child)
            && StartsAccessChainHop(parent)
                ? (
                    parent.GetAccessChainRoot(),
                    context.GetAccessChain(parent.GetAccessChainRoot())
                        .GetHopIndentOffset()
                )
                : context.GetDefaultChildBaseline(parent, child);
    }

    private static bool StartsAccessChainHop(PostfixUnaryExpressionSyntax node) =>
        node.IsKind(SyntaxKind.SuppressNullableWarningExpression)
        && node.Parent is MemberAccessExpressionSyntax access
        && access.Expression == node;
}
