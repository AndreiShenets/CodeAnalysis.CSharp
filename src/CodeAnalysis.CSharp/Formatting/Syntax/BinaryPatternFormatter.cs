using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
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

    protected override void ReformatLayout(BinaryPatternSyntax node, FormatContext context)
    {
        if (!WillChop(GetUnitRoot(node), context, includeWidth: true))
        {
            return;
        }

        uint indentCount = context.GetBaseline(node) + GetOperatorExtraLevel(node, context);

        bool operatorStaysTrailing =
            context.OnSameLine(node.Left, node.OperatorToken)
            && !context.OnSameLine(node.OperatorToken, node.Right)
            && !context.JoinWhitespaceOnly(node.OperatorToken, node.Right, InlineSeparator.Space);

        if (!operatorStaysTrailing)
        {
            _ = context.JoinWhitespaceOnly(node.OperatorToken, node.Right, InlineSeparator.Space);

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

    protected override bool WillBeMultiline(BinaryPatternSyntax node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDefault(node, includeWidth) || WillChop(node, context, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        BinaryPatternSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            (child == parent.OperatorToken || child == parent.Right)
            && (context.IsLineLeading(child) || (child.IsNode && context.IsLineLeading(parent.OperatorToken)))
                ? (parent, GetOperatorExtraLevel(parent, context))
                : context.GetDefaultChildBaseline(parent, child)
        );

    private const int ChopOperandLimit = 3;
    private const uint ChopTextLimit = 50;

    internal static BinaryPatternSyntax GetUnitRoot(BinaryPatternSyntax node)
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
            || (root.Parent is IsPatternExpressionSyntax host && context.IsLeading(host.IsKeyword))
                ? 0u
                : 1u;
    }

    private static bool WillChop(BinaryPatternSyntax node, FormatContext context, bool includeWidth)
    {
        UnitFacts facts = new();
        Collect(node, context, includeWidth, facts);

        SyntaxToken first = node.GetFirstToken();
        SyntaxToken last = node.GetLastToken();

        return facts.Operators + 1 > ChopOperandLimit
            || facts.HasBreak
            || facts.HasMultilineOperand
            || context.IsJoinedSyntaxWidthExceeded(first, last, ChopTextLimit)
            || (
                includeWidth
                && (
                    context.IsMaxLineLengthExceeded(first)
                    || (context.IsMultiline(node) && context.IsJoinedMaxLineLengthExceeded(first, last))
                )
            );
    }

    private static void Collect(BinaryPatternSyntax node, FormatContext context, bool includeWidth, UnitFacts facts)
    {
        facts.Operators++;

        facts.HasBreak |=
            !context.OnSameLine(node.Left, node.OperatorToken) || !context.OnSameLine(node.OperatorToken, node.Right);

        foreach (PatternSyntax operand in new[] { node.Left, node.Right })
        {
            if (operand is BinaryPatternSyntax member)
            {
                Collect(member, context, includeWidth, facts);
            }
            else
            {
                facts.HasMultilineOperand |= context.WillBeMultiline(operand, includeWidth);
            }
        }
    }

    private sealed class UnitFacts
    {
        internal int Operators { get; set; }
        internal bool HasBreak { get; set; }
        internal bool HasMultilineOperand { get; set; }
    }
}
