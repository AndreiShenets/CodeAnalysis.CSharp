using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Joins whitespace-only breaks inside the type parentheses and between the operator and its operand with no
/// separator; protective trivia keeps the operand on its own line at the cast expression's baseline + 1 with
/// structural gaps removed, and keeps a guarded parenthesis break as authored. No width-driven break is
/// selected. The containing owner places the node; both parts keep their interiors.
/// </summary>
/// <example>At baseline 2 with default options:
/// <code>
/// // Before:
///         int x = (int)
///             o;
/// // After (Changed = true):
///         int x = (int)o;
/// // Before:
///         return (long) // keep
///         x;
/// // After (Changed = true; the comment protects the separation):
///         return (long) // keep
///             x;
/// // Before:
///         int x = (
///             int
///         )o;
/// // After (Changed = true):
///         int x = (int)o;
/// </code></example>
internal sealed class CastExpressionFormatter : SyntaxFormatter<CastExpressionSyntax>
{
    internal static CastExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(CastExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    private static InlineSeparator? InlineSeparatorFor(
        CastExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
            _ when left.Is(node.Type) => InlineSeparator.None,
            _ when left.Is(node.CloseParenToken) => InlineSeparator.None,
            _ => null
        };

    protected override void Join(CastExpressionSyntax node, FormatContext context)
    {
        _ = context.JoinWhitespaceOnly(node.OpenParenToken, node.Type, InlineSeparator.None);
        _ = context.JoinWhitespaceOnly(node.Type, node.CloseParenToken, InlineSeparator.None);
        _ = context.JoinWhitespaceOnly(node.CloseParenToken, node.Expression, InlineSeparator.None);
    }

    protected override void ReformatLayout(CastExpressionSyntax node, FormatContext context)
    {
        _ = context.ReformatUnaryOperandBoundary(
            node.CloseParenToken,
            node.Expression,
            context.GetBaseline(node)
        );
    }

    protected override bool WillBeMultiline(CastExpressionSyntax node, FormatContext context, bool includeWidth) =>
        context.StaysSeparated(node.CloseParenToken, node.Expression)
        || context.StaysSeparated(node.OpenParenToken, node.Type)
        || context.StaysSeparated(node.Type, node.CloseParenToken)
        || context.WillBeMultiline(node.Type, includeWidth)
        || context.WillBeMultiline(node.Expression, includeWidth);

    protected override (SyntaxNode Left, SyntaxNode Right)? GetWidthPriorityPair(
        CastExpressionSyntax node,
        FormatContext context
    ) =>
        (node.Type, node.Expression);
}
