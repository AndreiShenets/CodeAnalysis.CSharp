using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Chops this conditional: <c>?</c> and <c>:</c> each lead their own line at the conditional's baseline + 1
/// and join their branch. Only this conditional's condition/<c>?</c>/when-true/<c>:</c>/when-false
/// boundaries change; branches and nested conditionals keep their interiors and chop through their own
/// visits. Protective trivia keeps an operator trailing and its branch below it. See
/// <see cref="WillChop"/> for the triggers.
/// </summary>
/// <example>At default options, with the conditional starting at baseline 3:
/// <code>
/// // Before:
/// var size =
///     hasItems ?
///         items.Count :
///
///         0;
/// var kind =
///     isA ? 1 : isB ? 2 : 0;
/// var label = isEnabled ? "on" : "off";
/// // After:
/// var size =
///     hasItems
///         ? items.Count
///         : 0;
/// var kind =
///     isA
///         ? 1
///         : isB
///             ? 2
///             : 0;
/// var label = isEnabled ? "on" : "off";
/// </code></example>
internal sealed class ConditionalExpressionFormatter : SyntaxFormatter<ConditionalExpressionSyntax>
{
    internal static ConditionalExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ConditionalExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        ConditionalExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Condition) => InlineSeparator.Space,
            _ when left.Is(node.QuestionToken) => InlineSeparator.Space,
            _ when left.Is(node.WhenTrue) => InlineSeparator.Space,
            _ when left.Is(node.ColonToken) => InlineSeparator.Space,
            _ => null
        };

    /// <summary>
    /// Each operator joins its branch unless the branch requires its own leading line; a guarded break keeps the
    /// operator trailing.
    /// </summary>
    protected override void Join(ConditionalExpressionSyntax node, FormatContext context)
    {
        if (!context.RequiresLeadingLine(node.WhenTrue))
        {
            _ = context.JoinWhitespaceOnly(node.QuestionToken, node.WhenTrue, InlineSeparator.Space);
        }

        if (!context.RequiresLeadingLine(node.WhenFalse))
        {
            _ = context.JoinWhitespaceOnly(node.ColonToken, node.WhenFalse, InlineSeparator.Space);
        }
    }

    protected override void ReformatLayout(ConditionalExpressionSyntax node, FormatContext context)
    {
        if (!WillBeMultiline(node, context, includeWidth: true))
        {
            return;
        }

        uint indentCount = context.GetBaseline(node) + GetOperatorOffset(node, context);
        bool questionTrailing = StaysTrailing(node.Condition, node.QuestionToken, node.WhenTrue, context);
        bool colonTrailing = StaysTrailing(node.WhenTrue, node.ColonToken, node.WhenFalse, context);

        PlaceBranch(
            node.Condition,
            node.QuestionToken,
            node.WhenTrue,
            questionTrailing,
            indentCount,
            context
        );

        PlaceBranch(
            node.WhenTrue,
            node.ColonToken,
            node.WhenFalse,
            colonTrailing,
            indentCount,
            context
        );
    }

    protected override bool WillBeMultiline(
        ConditionalExpressionSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.IsMultilineByDirectParts(node, includeWidth)
        || !context.OnSameLine(
            node.QuestionToken,
            node.WhenTrue.GetFirstToken()
        )
        || !context.OnSameLine(node.ColonToken, node.WhenFalse.GetFirstToken())
        || IsConditional(node.WhenTrue)
        || IsConditional(node.WhenFalse)
        || IsNested(node)
        || context.IsSyntaxWidthExceeded(
            node.GetFirstToken(),
            node.GetLastToken(),
            ChopTextLimit
        )
        || (
            includeWidth
            && context.IsMaxLineLengthExceeded(node.GetFirstToken())
        );

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ConditionalExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    )
    {
        if (context.GetAttachedChildBaseline(parent, child) is { } attached)
        {
            return attached;
        }

        if (child != parent.Condition
            && (
                context.IsLineLeading(child)
                || (
                    child.Is(parent.WhenTrue)
                    && context.IsLineLeading(parent.QuestionToken)
                )
                || (
                    child.Is(parent.WhenFalse)
                    && context.IsLineLeading(parent.ColonToken)
                )
            )
        )
        {
            bool belowLeadingOperator =
                context.IsLineLeading(child)
                && (
                    (
                        child.Is(parent.WhenTrue)
                        && context.IsLineLeading(parent.QuestionToken)
                    )
                    || (
                        child.Is(parent.WhenFalse)
                        && context.IsLineLeading(parent.ColonToken)
                    )
                );

            uint operatorOffset = GetOperatorOffset(parent, context);

            return (
                parent,
                belowLeadingOperator
                    ? operatorOffset + 1u
                    : operatorOffset
            );
        }

        return context.GetDefaultChildBaseline(parent, child);
    }


    private const uint ChopTextLimit = 50;

    private static uint GetOperatorOffset(ConditionalExpressionSyntax node, FormatContext context) =>
        !context.IsLeading(node)
        && node.Condition is BinaryExpressionSyntax
        && (
            context.SpansLines(
                node.Condition.GetFirstToken(),
                node.Condition.GetLastToken()
            )
            || context.WillBeMultiline(node.Condition, includeWidth: true)
        )
            ? 2u
            : 1u;

    private static bool StaysTrailing(
        ExpressionSyntax before,
        SyntaxToken operatorToken,
        ExpressionSyntax branch,
        FormatContext context
    ) =>
        !context.OnSameLine(operatorToken, branch)
        && context.OnSameLine(before, operatorToken)
        && !context.CanJoin(branch);

    private static void PlaceBranch(
        ExpressionSyntax before,
        SyntaxToken operatorToken,
        ExpressionSyntax branch,
        bool trailing,
        uint indentCount,
        FormatContext context
    )
    {
        if (!trailing)
        {
            _ = context.ReformatBoundary(
                before,
                operatorToken,
                BoundaryLayout.Structural(indentCount, breakRequired: true)
            );
        }

        bool requiresLeadingLine =
            !trailing
            && context.RequiresLeadingLine(branch);

        uint branchIndent =
            requiresLeadingLine
                ? indentCount + 1
                : indentCount;

        _ = context.ReformatBoundary(
            operatorToken,
            branch,
            BoundaryLayout.Structural(branchIndent, trailing || requiresLeadingLine)
        );
    }

    private static bool IsNested(ConditionalExpressionSyntax node) =>
        node.Parent is ConditionalExpressionSyntax parent
        && (
            node == parent.WhenTrue
            || node == parent.WhenFalse
        );

    private static bool IsConditional(ExpressionSyntax branch)
    {
        while (branch is ParenthesizedExpressionSyntax parentheses)
        {
            branch = parentheses.Expression;
        }

        return branch is ConditionalExpressionSyntax;
    }
}
