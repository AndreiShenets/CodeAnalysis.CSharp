using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Places the catch filter's parentheses and filter-expression start.</summary>
/// <example>With filter level 3 and default options:
/// <code>
/// // Before:
///             when
///             (a)
/// // After:
///             when (a)
/// // Before:
///             when (a
///                 &amp;&amp; b)
/// // After (Changed = true; the expression interior is unchanged):
///             when (
///                 a
///                 &amp;&amp; b
///             )
/// </code>
/// </example>
internal sealed class CatchFilterClauseFormatter : SyntaxFormatter<CatchFilterClauseSyntax>
{
    internal static CatchFilterClauseFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(CatchFilterClauseSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.WhenKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                    _ when left.Is(node.FilterExpression) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void Join(CatchFilterClauseSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.WhenKeyword, node.OpenParenToken, InlineSeparator.Space);

    protected override void ReformatLayout(CatchFilterClauseSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        bool leading = context.IsLeading(node);
        bool multiline = context.WillBeMultiline(node.FilterExpression);

        SyntaxToken operandStart = node.FilterExpression.GetFirstToken();
        bool openerInline = context.OnSameLine(node.WhenKeyword, node.OpenParenToken);
        uint parenIndent = indent + (openerInline ? 0u : 1u);
        bool closerBreak = !context.OnSameLine(node.FilterExpression, node.CloseParenToken);

        bool aligned =
            leading
            && !closerBreak
            && context.StartsOneIndentLevelAfter(operandStart, node.WhenKeyword)
            && context.CanAlignInParenthesizedHeader(node.FilterExpression);

        _ = context.ReformatBoundary(
            node.WhenKeyword,
            node.OpenParenToken,
            BoundaryLayout.Structural(parenIndent, breakRequired: false)
        );

        _ = context.ReformatBoundary(
            node.OpenParenToken,
            node.FilterExpression,
            BoundaryLayout.Structural(
                parenIndent + 1,
                breakRequired: (multiline || closerBreak) && !aligned
            )
        );

        bool closerSeparated =
            multiline
            || closerBreak
            || !context.OnSameLine(node.OpenParenToken, operandStart);

        _ = context.ReformatBoundary(
            node.FilterExpression,
            node.CloseParenToken,
            BoundaryLayout.Structural(parenIndent, breakRequired: closerSeparated)
        );

        if (openerInline
            && context.OnSameLine(node.OpenParenToken, operandStart)
            && !(
                leading
                && context.FollowsNarrowLeftPart(operandStart)
            )
            && context.IsMaxLineLengthExceeded(node.GetFirstToken())
        )
        {
            _ = context.ReformatBoundary(
                node.OpenParenToken,
                node.FilterExpression,
                BoundaryLayout.Structural(parenIndent + 1, breakRequired: true)
            );

            _ = context.ReformatBoundary(
                node.FilterExpression,
                node.CloseParenToken,
                BoundaryLayout.Structural(parenIndent, breakRequired: true)
            );
        }
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        CatchFilterClauseSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.ApplyGuardedParentheses(
            parent,
            child,
            parent.WhenKeyword,
            parent.OpenParenToken,
            parent.CloseParenToken,
            child.Kind()
                is SyntaxKind.OpenParenToken
                or SyntaxKind.CloseParenToken
                ? (parent, 0u)
                : context.GetDefaultChildBaseline(parent, child)
        );
}
