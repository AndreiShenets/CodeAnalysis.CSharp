using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Formats the assignment target / operator and operator / value boundaries for every assignment kind.
/// An operator alone on its line joins the target, or else the value, at a whitespace-only boundary.
/// A separated operator starts at the assignment baseline + 1, and a multiline target moves its operator
/// there, taking a value it trailed across a whitespace-only break along. A separated value starts one level beyond
/// a trailing operator, two levels beyond the baseline after a leading operator, or at the enclosing target's
/// level for a chained-assignment target. A multiline or over-width value moves below a trailing operator,
/// unless the assignment is a leading discard (<c>_ =</c>) or width alone cannot gain after a narrow target.
/// The containing owner places the assignment's start
/// and end; operand interiors and inline spacing stay unchanged.
/// </summary>
/// <example>At assignment baseline 2 with default options and max_line_length = 20:
/// <code>
/// // Before:
/// class C
/// {
///     void M(int a, int b, int total)
///     {
///         a
///             +=
///
///       1;
///
///         total = 1234567;
///
///         a =
///             b =
///                 a = 1;
///     }
/// }
/// // After:
/// class C
/// {
///     void M(int a, int b, int total)
///     {
///         a +=
///             1;
///
///         total =
///             1234567;
///
///         a =
///             b =
///             a = 1;
///     }
/// }
/// // Before and after (unchanged: an authored leading operator keeps its inline value):
///         a
///             = "A string longer than the configured limit";
/// </code></example>
internal sealed class AssignmentExpressionFormatter : SyntaxFormatter<AssignmentExpressionSyntax>
{
    internal static AssignmentExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(AssignmentExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        AssignmentExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Left) => InlineSeparator.Space,
            _ when left.Is(node.OperatorToken) => InlineSeparator.Space,
            _ => null
        };

    protected override void ReformatLayout(AssignmentExpressionSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);
        bool targetMultiline = context.WillBeMultiline(node.Left, includeWidth: false);
        bool rightWasInline = context.OnSameLine(node.OperatorToken, node.Right);

        uint trailingRightIndent =
            rightWasInline
                ? GetTrailingRightIndent(node, indentCount)
                : context.GetBaseline(node.Right);

        bool targetChopsForWidth =
            !targetMultiline
            && context.OnSameLine(node.Left, node.OperatorToken)
            && context.IsMaxLineLengthExceeded(
                node.OperatorToken,
                context.Root,
                node.OperatorToken,
                includeRetainedBoundaryTrivia: true
            )
            && context.WillBeMultiline(node.Left);

        bool valueMultiline = context.WillBeMultiline(node.Right);

        bool operatorChanged =
            context.ReformatBoundary(
                node.Left,
                node.OperatorToken,
                BoundaryLayout.Structural(
                    indentCount + 1,
                    targetMultiline || targetChopsForWidth
                )
            );

        bool leadingOperator = !context.OnSameLine(node.Left, node.OperatorToken);
        bool rightInline = context.OnSameLine(node.OperatorToken, node.Right);

        if (operatorChanged && leadingOperator && !rightInline)
        {
            rightInline = context.JoinWhitespaceOnly(node.OperatorToken, node.Right, InlineSeparator.Space);
        }

        bool breakRequired =
            !leadingOperator
            && rightInline
            && !IsLeadingDiscard(node, context)
            && (valueMultiline || CanSplitForWidth(node, context));

        uint rightIndent =
            leadingOperator
                ? indentCount + 2
                : trailingRightIndent;

        _ = context.ReformatBoundary(
            node.OperatorToken,
            node.Right,
            BoundaryLayout.Structural(rightIndent, breakRequired)
        );
    }

    protected override bool WillBeMultiline(
        AssignmentExpressionSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.IsMultilineByDirectParts(node, includeWidth)
        || (includeWidth && CanSplitForWidth(node, context));

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        AssignmentExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    )
    {
        if (context.GetAttachedChildBaseline(parent, child) is { } attached)
        {
            return attached;
        }

        bool lineLeading = context.IsLineLeading(child);

        if (child.Is(parent.Right))
        {
            bool assignment = child.AsNode() is AssignmentExpressionSyntax;

            if (lineLeading
                && assignment
                && IsChainedTarget(parent)
            )
            {
                return (parent, 0);
            }

            if (context.IsLineLeading(parent.OperatorToken)
                && (lineLeading || !assignment)
            )
            {
                return (parent.OperatorToken, lineLeading ? 1u : 0u);
            }
        }

        return context.GetDefaultChildBaseline(parent, child);
    }


    /// <summary>Joins a lone operator to its target, or to its value when the target will be multiline.</summary>
    protected override void Join(AssignmentExpressionSyntax node, FormatContext context)
    {
        if (context.OnSameLine(node.Left, node.OperatorToken)
            || context.OnSameLine(node.OperatorToken, node.Right)
        )
        {
            return;
        }

        if (context.WillBeMultiline(node.Left, includeWidth: false)
            || !context.JoinWhitespaceOnly(node.Left, node.OperatorToken, InlineSeparator.Space)
        )
        {
            _ = context.JoinWhitespaceOnly(node.OperatorToken, node.Right, InlineSeparator.Space);
        }
    }

    private static uint GetTrailingRightIndent(AssignmentExpressionSyntax node, uint indentCount) =>
        node.Right is AssignmentExpressionSyntax
        && IsChainedTarget(node)
            ? indentCount
            : indentCount + 1;

    private static bool IsChainedTarget(AssignmentExpressionSyntax node) =>
        node.Parent is AssignmentExpressionSyntax outer
        && outer.Right == node;

    private static bool IsLeadingDiscard(AssignmentExpressionSyntax node, FormatContext context) =>
        node.IsKind(SyntaxKind.SimpleAssignmentExpression)
        && node.Left is IdentifierNameSyntax { Identifier.ValueText: "_" }
        && context.IsLeading(node);

    private static bool CanSplitForWidth(AssignmentExpressionSyntax node, FormatContext context) =>
        !IsLeadingDiscard(node, context)
        && context.GetTrailingTrivia(node.OperatorToken)
            .All(static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia))
        && !context.FollowsNarrowLeftPart(node.Right.GetFirstToken())
        && context.IsMaxLineLengthExceeded(node.OperatorToken);
}
