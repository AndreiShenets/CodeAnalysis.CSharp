using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Sets the inline gaps between this binary expression's own parts to the separators of Roslyn's default C#
/// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
/// </summary>
/// <example><code><![CDATA[
/// // Before:
/// x  >  0
/// // After:
/// x > 0
/// ]]></code></example>
internal sealed class BinaryExpressionFormatter : SyntaxFormatter<BinaryExpressionSyntax>
{
    internal static BinaryExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(BinaryExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        BinaryExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Left) => InlineSeparator.Space,
            _ when left.Is(node.OperatorToken) => InlineSeparator.Space,
            _ => null
        };

    /// <summary>The operator joins its right operand; a guarded break keeps the operator trailing.</summary>
    protected override void Join(BinaryExpressionSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.OperatorToken, node.Right, InlineSeparator.Space);

    protected override void ReformatLayout(BinaryExpressionSyntax node, FormatContext context)
    {
        BinaryExpressionSyntax root = GetUnitRoot(node);

        if (!WillChop(root, context, includeWidth: true))
        {
            return;
        }

        uint indentCount = context.GetBaseline(root) + GetOperatorExtraLevel(root, context);
        bool operatorInline = context.OnSameLine(node.Left, node.OperatorToken);

        bool operatorStaysTrailing =
            !context.OnSameLine(node.OperatorToken, node.Right)
            && operatorInline;

        if (!operatorStaysTrailing)
        {
            _ = context.ReformatBoundary(
                node.Left,
                node.OperatorToken,
                BoundaryLayout.Structural(indentCount, breakRequired: true)
            );
        }

        _ = context.ReformatBoundary(
            node.OperatorToken,
            node.Right,
            BoundaryLayout.Structural(indentCount, operatorStaysTrailing)
        );
    }

    protected override bool WillBeMultiline(BinaryExpressionSyntax node, FormatContext context, bool includeWidth) =>
        WillChop(node, context, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        BinaryExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    )
    {
        if (context.GetAttachedChildBaseline(parent, child) is { } attached)
        {
            return attached;
        }

        if (
            (
                child.Is(parent.OperatorToken)
                || child.Is(parent.Right)
            )
            && (
                context.IsLineLeading(child)
                || (
                    child.IsNode
                    && context.IsLineLeading(parent.OperatorToken)
                )
            )
        )
        {
            BinaryExpressionSyntax root = GetUnitRoot(parent);

            return (
                root,
                GetOperatorExtraLevel(root, context)
            );
        }

        return context.GetDefaultChildBaseline(parent, child);
    }


    private const int ChopOperandLimit = 3;
    private const uint ChopTextLimit = 50;

    private static BinaryExpressionSyntax GetUnitRoot(BinaryExpressionSyntax node)
    {
        while (
            node.Parent is BinaryExpressionSyntax parent
            && parent.IsUnitMember(node)
        )
        {
            node = parent;
        }

        return node;
    }

    /// <summary>
    /// Returns the extra indentation level for chopped operators of <paramref name="root"/>: <c>0</c> when the unit
    /// starts its line outside a multi-entry positional list, and <c>1</c> otherwise.
    /// </summary>
    /// <example><code><![CDATA[
    /// // Multi-entry positional list (+1):
    /// Check(
    ///     first,
    ///     "a"
    ///         + "b",
    ///     rows
    /// );
    /// // Single-entry list or named/assigned value (+0):
    /// Use(
    ///     isA
    ///     && isB
    /// );
    /// var x =
    ///     "a"
    ///     + "b";
    /// ]]></code></example>
    private static uint GetOperatorExtraLevel(BinaryExpressionSyntax root, FormatContext context) =>
        context.IsLeading(root)
        && !IsPositionalMultiEntryListItem(root)
            ? 0u
            : 1u;

    /// <summary>
    /// Tests whether <paramref name="root"/> (or its enclosing left-operand binary chain) is a positional entry in a
    /// comma-separated list with more than one entry.
    /// </summary>
    /// <example>
    /// Returns <c>true</c> for <c>"a" + "b"</c> in <c>Check(first, "a" + "b")</c>, <c>[first, "a" + "b"]</c>,
    /// <c>new[] { first, "a" + "b" }</c>, <c>(first, "a" + "b")</c>, and <c>[MyAttr("a", "b" + "c")]</c>;
    /// returns <c>false</c> for <c>Use("a" + "b")</c>, <c>Check(first, csv: "a" + "b")</c>, and
    /// <c>var x = "a" + "b"</c>.
    /// </example>
    private static bool IsPositionalMultiEntryListItem(BinaryExpressionSyntax root)
    {
        SyntaxNode current = root;

        while (
            current.Parent is BinaryExpressionSyntax parent
            && parent.Left == current
        )
        {
            current = parent;
        }

        return current.Parent switch
        {
            ArgumentSyntax argument
                when
                    argument.NameColon is null
                    && argument.Parent is BaseArgumentListSyntax list
                => list.Arguments.Count > 1,

            ArgumentSyntax argument
                when
                    argument.NameColon is null
                    && argument.Parent is TupleExpressionSyntax
                => true,

            AttributeArgumentSyntax argument
                when
                    argument.NameEquals is null
                    && argument.NameColon is null
                    && argument.Parent is AttributeArgumentListSyntax list
                => list.Arguments.Count > 1,

            ExpressionElementSyntax element
                when element.Parent is CollectionExpressionSyntax collection
                => collection.Elements.Count > 1,

            InitializerExpressionSyntax initializer => initializer.Expressions.Count > 1,
            _ => false
        };
    }

    private static bool WillChop(BinaryExpressionSyntax node, FormatContext context, bool includeWidth)
    {
        Stack<BinaryExpressionSyntax> pending = new([node]);
        int operators = 0;

        while (pending.Count > 0)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            BinaryExpressionSyntax current = pending.Pop();

            if (++operators >= ChopOperandLimit
                || !context.OnSameLine(current.Left, current.OperatorToken)
                || !context.OnSameLine(
                    current.OperatorToken,
                    current.Right.GetFirstToken()
                )
            )
            {
                return true;
            }

            foreach (ExpressionSyntax operand in new[] { current.Left, current.Right })
            {
                if (operand is BinaryExpressionSyntax member
                    && current.IsUnitMember(member)
                )
                {
                    pending.Push(member);
                }
                else if (context.WillBeMultiline(operand, includeWidth))
                {
                    return true;
                }
            }
        }

        SyntaxToken first = node.GetFirstToken();
        SyntaxToken last = node.GetLastToken();

        return
            (
                UsesCompactTextLimit(node, operators)
                && context.IsSyntaxWidthExceeded(first, last, ChopTextLimit)
            )
            || HasCrowdedParenthesizedClosers(node, last)
            || (
                includeWidth
                && context.IsMaxLineLengthExceeded(first)
            );
    }

    private static bool HasCrowdedParenthesizedClosers(BinaryExpressionSyntax node, SyntaxToken last) =>
        node.Parent is ParenthesizedExpressionSyntax
        && IsGroupingBinary(node)
        && IsCloserToken(last)
        && IsCloserToken(last.GetPreviousToken());

    private static bool IsCloserToken(SyntaxToken token) =>
        token.IsKind(SyntaxKind.CloseParenToken)
        || token.IsKind(SyntaxKind.CloseBracketToken);

    private static bool UsesCompactTextLimit(BinaryExpressionSyntax node, int operators) =>
        operators >= 2
        || IsGroupingBinary(node);

    private static bool IsGroupingBinary(BinaryExpressionSyntax node) =>
        node.Kind()
            is SyntaxKind.LogicalAndExpression
            or SyntaxKind.LogicalOrExpression
            or SyntaxKind.CoalesceExpression
            or SyntaxKind.BitwiseOrExpression
            or SyntaxKind.BitwiseAndExpression
            or SyntaxKind.ExclusiveOrExpression;
}
