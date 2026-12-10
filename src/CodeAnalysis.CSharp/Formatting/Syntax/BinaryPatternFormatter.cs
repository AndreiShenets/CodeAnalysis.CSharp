using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of binary pattern syntax.</summary>
/// <example>At arm baseline 3 with default options:
/// <code>
/// // Before:
///             &gt; 0 and &lt; 10 or &gt; 100 and &lt; 200 =&gt; "a",
/// // After (the arm then moves its arrow):
///             &gt; 0
///             and &lt; 10
///             or &gt; 100
///             and &lt; 200
///                 =&gt; "a",
/// // Before and after (unchanged):
///             &gt; 0 and &lt; 10 =&gt; "b",
/// </code></example>
internal sealed class BinaryPatternFormatter : SyntaxFormatter<BinaryPatternSyntax>
{
    internal static BinaryPatternFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(BinaryPatternSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.Left) => InlineSeparator.Space,
                    _ when left.Is(node.OperatorToken) => InlineSeparator.Space,
                    _ => null
                }
        );

    /// <summary>The operator joins its right operand; a guarded break keeps the operator trailing.</summary>
    protected override void Join(BinaryPatternSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.OperatorToken, node.Right, InlineSeparator.Space);

    protected override void ReformatLayout(BinaryPatternSyntax node, FormatContext context)
    {
        if (!WillChop(GetUnitRoot(node), context, includeWidth: true))
        {
            return;
        }

        uint indentCount = context.GetBaseline(node) + GetOperatorExtraLevel(node, context);

        bool rightStartsWithMultilineProperty =
            PropertyPatternClauseFormatter.StartsWithMultilinePropertyPattern(node.Right, context);

        bool operatorStaysTrailing =
            context.OnSameLine(node.Left, node.OperatorToken)
            && !context.OnSameLine(node.OperatorToken, node.Right)
            && (
                !rightStartsWithMultilineProperty
                || context.StaysSeparated(node.OperatorToken, node.Right)
            );

        if (!operatorStaysTrailing)
        {
            _ = context.ReformatBoundary(
                node.Left,
                node.OperatorToken,
                BoundaryLayout.Structural(indentCount, breakRequired: true)
            );
        }

        uint rightIndent;

        if (rightStartsWithMultilineProperty)
        {
            (SyntaxNodeOrToken source, uint offset) =
                PropertyPatternClauseFormatter.GetBinaryPropertyPatternBaseline(node);

            rightIndent = context.GetBaseline(source) + offset;
        }
        else
        {
            rightIndent = indentCount;
        }

        _ = context.ReformatBoundary(
            node.OperatorToken,
            node.Right,
            BoundaryLayout.Structural(
                rightIndent,
                operatorStaysTrailing
                || rightStartsWithMultilineProperty
            )
        );
    }

    protected override bool WillBeMultiline(BinaryPatternSyntax node, FormatContext context, bool includeWidth) =>
        WillChop(node, context, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        BinaryPatternSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            (
                child == parent.OperatorToken
                || child == parent.Right
            )
            && (
                context.IsLineLeading(child)
                || (
                    child.IsNode
                    && context.IsLineLeading(parent.OperatorToken)
                )
            )
                ? (parent, GetOperatorExtraLevel(parent, context))
                : context.GetDefaultChildBaseline(parent, child)
        );

    private const int ChopOperandLimit = 3;
    private const uint ChopTextLimit = 50;

    private static BinaryPatternSyntax GetUnitRoot(BinaryPatternSyntax node)
    {
        while (node.Parent is BinaryPatternSyntax parent)
        {
            node = parent;
        }

        return node;
    }

    private static uint GetOperatorExtraLevel(BinaryPatternSyntax node, FormatContext context)
    {
        BinaryPatternSyntax root = GetUnitRoot(node);

        return context.IsLeading(root)
            || (
                root.Parent is IsPatternExpressionSyntax host
                && context.IsLeading(host.IsKeyword)
            )
                ? 0u
                : 1u;
    }

    private static bool WillChop(BinaryPatternSyntax node, FormatContext context, bool includeWidth)
    {
        Stack<BinaryPatternSyntax> pending = new([node]);
        int operators = 0;

        while (pending.Count > 0)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            BinaryPatternSyntax current = pending.Pop();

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

            foreach (PatternSyntax operand in new[] { current.Left, current.Right })
            {
                if (operand is BinaryPatternSyntax member)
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

        return context.IsSyntaxWidthExceeded(first, last, ChopTextLimit)
            || (
                includeWidth
                && context.IsMaxLineLengthExceeded(first)
            );
    }
}
