using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Places the if statement's parentheses, condition start, embedded statement and else clause.</summary>
/// <example>With statement level 2 and default options:
/// <code>
/// // Before:
///         if
///             (a) return; else { }
/// // After:
///         if (a)
///             return;
///         else { }
/// // Before:
///         if // keep
///             (a
///                 &amp;&amp; b) return;
/// // After (Changed = true; the condition interior is unchanged):
///         if // keep
///             (
///                 a
///                 &amp;&amp; b
///             )
///             return;
/// </code>
/// </example>
internal sealed class IfStatementFormatter : SyntaxFormatter<IfStatementSyntax>
{
    internal static IfStatementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(IfStatementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.IfKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                    _ when left.Is(node.Condition) => InlineSeparator.None,
                    _ when left.Is(node.CloseParenToken) => InlineSeparator.Space,
                    _ when left.Is(node.Statement) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(IfStatementSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.IfKeyword, node.OpenParenToken, InlineSeparator.Space);

    protected override void ReformatLayout(IfStatementSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        bool leading = context.IsLeading(node);
        bool multiline = context.WillBeMultiline(node.Condition);

        SyntaxToken operandStart = node.Condition.GetFirstToken();
        bool openerInline = context.OnSameLine(node.IfKeyword, node.OpenParenToken);
        uint parenIndent = indent + (openerInline ? 0u : 1u);
        bool closerBreak = !context.OnSameLine(node.Condition, node.CloseParenToken);

        bool aligned =
            leading
            && context.StartsOneIndentLevelAfter(operandStart, node.IfKeyword)
            && context.CanAlignInParenthesizedHeader(node.Condition);

        _ = context.ReformatBoundary(
            node.IfKeyword,
            node.OpenParenToken,
            BoundaryLayout.Structural(parenIndent, breakRequired: false)
        );

        _ = context.ReformatBoundary(
            node.OpenParenToken,
            node.Condition,
            BoundaryLayout.Structural(
                parenIndent + 1,
                breakRequired: multiline ? !aligned : closerBreak
            )
        );

        bool closerSeparated =
            multiline
            || closerBreak
            || !context.OnSameLine(node.OpenParenToken, operandStart);

        _ = context.ReformatBoundary(
            node.Condition,
            node.CloseParenToken,
            BoundaryLayout.Structural(parenIndent, breakRequired: closerSeparated)
        );

        uint bodyIndent =
            node.Statement is BlockSyntax
                ? indent
                : indent + 1;

        _ = context.ReformatBoundary(
            node.CloseParenToken,
            node.Statement,
            BoundaryLayout.Structural(bodyIndent, breakRequired: true)
        );

        if (node.Else is { } elseClause)
        {
            _ = context.ReformatBoundary(
                node.Statement,
                elseClause,
                BoundaryLayout.Structural(indent, breakRequired: true)
            );
        }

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
                node.Condition,
                BoundaryLayout.Structural(parenIndent + 1, breakRequired: true)
            );

            _ = context.ReformatBoundary(
                node.Condition,
                node.CloseParenToken,
                BoundaryLayout.Structural(parenIndent, breakRequired: true)
            );
        }
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        IfStatementSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.ApplyGuardedParentheses(
            parent,
            child,
            parent.IfKeyword,
            parent.OpenParenToken,
            parent.CloseParenToken,
            child.Kind()
                is SyntaxKind.OpenParenToken
                or SyntaxKind.CloseParenToken
                or SyntaxKind.ElseClause
                ? (parent, 0u)
                : context.GetDefaultChildBaseline(parent, child)
        );
}
