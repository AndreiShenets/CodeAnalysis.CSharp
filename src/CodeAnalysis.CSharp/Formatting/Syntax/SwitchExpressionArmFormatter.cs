using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Formats the arm's when-clause start, arrow and result start at the arm baseline A; separated parts use
/// A + 1. The when clause starts its own line after a multiline or predicted-multiline pattern or when it is
/// multiline. <c>=&gt;</c> starts its own line after a multiline or predicted-multiline pattern without a when
/// clause or after a separated when clause.
/// The arrow/result boundary follows the arrow-clause rules: a missing space is inserted, a leading arrow
/// joins a whitespace-only separated result, a guarded result uses A + 2, and a multiline result after an
/// inline arrow starts below it. Width reductions, right to left: <c>=&gt; result</c> moves intact to A + 1,
/// then the when clause. Pattern, condition and result interiors stay with their owners.
/// </summary>
/// <example>At arm level 3 with default options:
/// <code>
/// // Before:
///             &gt; 0
///             and &lt; 99 =&gt; "a"
/// // After (the pattern interior is unchanged):
///             &gt; 0
///             and &lt; 99
///                 =&gt; "a"
/// </code>
/// With max_line_length = 43, <c>int n when n &gt; 9 =&gt; Describe(n),</c> at level 3 moves
/// <c>=&gt; Describe(n)</c> to its own line at level 4. <c>1 =&gt;  "one"</c> is unchanged.
/// </example>
internal sealed class SwitchExpressionArmFormatter : SyntaxFormatter<SwitchExpressionArmSyntax>
{
    internal static SwitchExpressionArmFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(SwitchExpressionArmSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        SwitchExpressionArmSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Pattern) => InlineSeparator.Space,
            _ when left.Is(node.EqualsGreaterThanToken) => InlineSeparator.Space,
            _ when left.Is(node.WhenClause) => InlineSeparator.Space,
            _ => null
        };

    /// <summary>A leading arrow joins its result unless the result requires its own leading line.</summary>
    protected override void Join(SwitchExpressionArmSyntax node, FormatContext context)
    {
        if (ArrowStartsLine(node, context)
            && !context.RequiresLeadingLine(node.Expression)
        )
        {
            _ = context.JoinWhitespaceOnly(node.EqualsGreaterThanToken, node.Expression, InlineSeparator.Space);
        }
    }

    private const uint WhenArmLengthThreshold = 70;
    private const uint WhenHeaderLengthThreshold = 50;

    protected override void ReformatLayout(SwitchExpressionArmSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);

        bool arrowOverWidth =
            !ArrowStartsLine(node, context)
            && (
                ExceedsWhenArmLength(node, context)
                || context.IsMaxLineLengthExceeded(node.EqualsGreaterThanToken)
            );

        bool includeWidth = !arrowOverWidth;
        bool patternMultiline = context.WillBeMultiline(node.Pattern, includeWidth);

        bool whenMultiline =
            node.WhenClause is { } when
            && context.WillBeMultiline(when, includeWidth);

        bool resultMultiline = context.WillBeMultiline(node.Expression, includeWidth);

        ReformatParts(
            node,
            context,
            indentCount,
            patternMultiline,
            whenMultiline,
            resultMultiline,
            WidthStep.None
        );

        if (arrowOverWidth)
        {
            ReformatParts(
                node,
                context,
                indentCount,
                patternMultiline,
                whenMultiline,
                resultMultiline,
                WidthStep.Arrow
            );
        }

        if (ArrowStartsLine(node, context)
            && node.WhenClause is { } clause
            && !WhenStartsLine(node, context)
            && !context.FollowsNarrowLeftPart(clause.WhenKeyword)
            && (
                ExceedsWhenHeaderLength(node, clause, context)
                || context.IsMaxLineLengthExceeded(clause.WhenKeyword)
            )
        )
        {
            ReformatParts(
                node,
                context,
                indentCount,
                patternMultiline,
                whenMultiline,
                resultMultiline,
                WidthStep.When
            );
        }
    }

    protected override bool WillBeMultiline(SwitchExpressionArmSyntax node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDirectParts(node, includeWidth)
        || ExceedsWhenArmLength(node, context)
        || (
            includeWidth
            && context.IsMaxLineLengthExceeded(node.EqualsGreaterThanToken)
        );

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        SwitchExpressionArmSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Is(parent.Expression)
        && context.IsLineLeading(parent.EqualsGreaterThanToken)
            ? (parent.EqualsGreaterThanToken, context.IsLineLeading(child) ? 1u : 0u)
            : context.GetDefaultChildBaseline(parent, child);

    private static void ReformatParts(
        SwitchExpressionArmSyntax node,
        FormatContext context,
        uint indentCount,
        bool patternMultiline,
        bool whenMultiline,
        bool resultMultiline,
        WidthStep widthStep
    )
    {
        SyntaxNode beforeArrow = node.Pattern;
        SyntaxToken arrow = node.EqualsGreaterThanToken;

        if (node.WhenClause is { } when)
        {
            _ = context.ReformatBoundary(
                node.Pattern,
                when,
                BoundaryLayout.Structural(
                    indentCount + 1,
                    widthStep == WidthStep.When
                    || patternMultiline
                    || whenMultiline
                )
            );

            beforeArrow = when;
        }

        bool arrowBreak =
            widthStep != WidthStep.None
            || (
                node.WhenClause is null
                    ? patternMultiline
                    : WhenStartsLine(node, context)
            );

        _ = context.ReformatBoundary(
            beforeArrow,
            arrow,
            BoundaryLayout.Structural(indentCount + 1, arrowBreak)
        );

        bool leadingArrow = ArrowStartsLine(node, context);
        bool requiresLeadingLine = context.RequiresLeadingLine(node.Expression);

        if (leadingArrow && !requiresLeadingLine)
        {
            _ = context.JoinWhitespaceOnly(arrow, node.Expression, InlineSeparator.Space);
        }

        _ = context.ReformatBoundary(
            arrow,
            node.Expression,
            BoundaryLayout.Structural(
                indentCount + (leadingArrow ? 2u : 1u),
                leadingArrow
                    ? requiresLeadingLine
                    : resultMultiline
            )
        );

        _ = context.SetInlineSeparator(
            arrow,
            node.Expression.GetFirstToken(),
            InlineSeparator.Space
        );
    }

    private static bool ExceedsWhenArmLength(SwitchExpressionArmSyntax node, FormatContext context) =>
        node.WhenClause is not null
        && context.OnSameLine(node.Pattern, node.Expression)
        && context.IsSyntaxWidthExceeded(
            node.GetFirstToken(),
            node.GetLastToken(),
            WhenArmLengthThreshold
        );

    private static bool ExceedsWhenHeaderLength(
        SwitchExpressionArmSyntax node,
        WhenClauseSyntax clause,
        FormatContext context
    ) =>
        context.OnSameLine(node.Pattern, clause.GetLastToken())
        && context.IsSyntaxWidthExceeded(
            node.GetFirstToken(),
            clause.GetLastToken(),
            WhenHeaderLengthThreshold
        );

    private static bool ArrowStartsLine(SwitchExpressionArmSyntax node, FormatContext context) =>
        context.IsLineLeading(node.EqualsGreaterThanToken);

    private static bool WhenStartsLine(SwitchExpressionArmSyntax node, FormatContext context) =>
        node.WhenClause is { } when
        && !context.OnSameLine(node.Pattern, when.WhenKeyword);

    private enum WidthStep
    {
        None,
        Arrow,
        When
    }
}
