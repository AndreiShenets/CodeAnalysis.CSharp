using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Places the lock statement's parentheses, expression start and embedded statement.</summary>
/// <example>With statement level 2 and default options:
/// <code>
/// // Before:
///         lock
///             (a) M();
/// // After:
///         lock (a)
///             M();
/// // Before:
///         lock (a)
///             lock (b)
///             {
///             }
/// // After (Changed = true; the nested lock places its own body):
///         lock (a)
///         lock (b)
///         {
///         }
/// // Before:
///         lock (a
///             ?? b) M();
/// // After (Changed = true; the expression interior is unchanged):
///         lock (
///             a
///             ?? b
///         )
///             M();
/// </code>
/// </example>
internal sealed class LockStatementFormatter : SyntaxFormatter<LockStatementSyntax>
{
    internal static LockStatementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(LockStatementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.LockKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                    _ when left.Is(node.Expression) => InlineSeparator.None,
                    _ when left.Is(node.CloseParenToken) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(LockStatementSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.LockKeyword, node.OpenParenToken, InlineSeparator.Space);

    protected override void ReformatLayout(LockStatementSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        bool leading = context.IsLeading(node);
        bool multiline = context.WillBeMultiline(node.Expression);

        SyntaxToken operandStart = node.Expression.GetFirstToken();
        bool openerInline = context.OnSameLine(node.LockKeyword, node.OpenParenToken);
        uint parenIndent = indent + (openerInline ? 0u : 1u);
        bool closerBreak = !context.OnSameLine(node.Expression, node.CloseParenToken);

        bool aligned =
            leading
            && context.StartsOneIndentLevelAfter(operandStart, node.LockKeyword)
            && context.CanAlignInParenthesizedHeader(node.Expression);

        _ = context.ReformatBoundary(
            node.LockKeyword,
            node.OpenParenToken,
            BoundaryLayout.Structural(parenIndent, breakRequired: false)
        );

        multiline |=
            !openerInline
            && context.OnSameLine(node.OpenParenToken, operandStart)
            && context.IsMaxLineLengthExceeded(node.OpenParenToken);

        _ = context.ReformatBoundary(
            node.OpenParenToken,
            node.Expression,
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
            node.Expression,
            node.CloseParenToken,
            BoundaryLayout.Structural(parenIndent, breakRequired: closerSeparated)
        );

        uint bodyIndent =
            node.Statement is BlockSyntax or LockStatementSyntax
                ? indent
                : indent + 1;

        _ = context.ReformatBoundary(
            node.CloseParenToken,
            node.Statement,
            BoundaryLayout.Structural(bodyIndent, breakRequired: true)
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
                node.Expression,
                BoundaryLayout.Structural(parenIndent + 1, breakRequired: true)
            );

            _ = context.ReformatBoundary(
                node.Expression,
                node.CloseParenToken,
                BoundaryLayout.Structural(parenIndent, breakRequired: true)
            );
        }
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        LockStatementSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.ApplyGuardedParentheses(
            parent,
            child,
            parent.LockKeyword,
            parent.OpenParenToken,
            parent.CloseParenToken,
            child.Kind()
                is SyntaxKind.OpenParenToken
                or SyntaxKind.CloseParenToken
                or SyntaxKind.LockStatement
                ? (parent, 0u)
                : context.GetDefaultChildBaseline(parent, child)
        );
}
