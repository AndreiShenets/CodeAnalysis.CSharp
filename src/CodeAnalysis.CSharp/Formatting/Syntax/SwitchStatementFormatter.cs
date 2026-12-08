using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Places the switch header, braces and whole direct sections.</summary>
/// <example>With statement level 2 and default options:
/// <code>
/// // Before:
///         switch
///         (value) { case 1: break; default: return; }
/// // After:
///         switch (value)
///         {
///             case 1: break;
///             default: return;
///         }
/// </code>
/// <c>switch (value)</c> followed by an already separated empty <c>{ }</c> is unchanged.
/// </example>
internal sealed class SwitchStatementFormatter : SyntaxFormatter<SwitchStatementSyntax>
{
    internal static SwitchStatementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(SwitchStatementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.SwitchKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                    _ when left.Is(node.Expression) => InlineSeparator.None,
                    _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
                    _ when left.Is(node.CloseParenToken) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(SwitchStatementSyntax node, FormatContext context)
    {
        if (node.OpenParenToken.RawKind != 0)
        {
            _ = context.JoinWhitespaceOnly(node.SwitchKeyword, node.OpenParenToken, InlineSeparator.Space);
        }
        else
        {
            _ = context.JoinWhitespaceOnly(node.SwitchKeyword, node.Expression, InlineSeparator.Space);
        }
    }

    protected override void ReformatLayout(SwitchStatementSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        bool leading = context.IsLeading(node);
        bool multiline = context.WillBeMultiline(node.Expression);
        bool hasParens = node.OpenParenToken.RawKind != 0;
        SyntaxToken expressionStart = node.Expression.GetFirstToken();

        if (hasParens)
        {
            bool openerInline = context.OnSameLine(node.SwitchKeyword, node.OpenParenToken);
            uint parenIndent = indent + (openerInline ? 0u : 1u);

            _ = context.ReformatBoundary(
                node.SwitchKeyword,
                node.OpenParenToken,
                BoundaryLayout.Structural(parenIndent, breakRequired: false)
            );

            bool aligned =
                leading
                && context.StartsOneIndentLevelAfter(expressionStart, node.SwitchKeyword)
                && context.CanAlignInParenthesizedHeader(node.Expression);

            bool closerBreak = !context.OnSameLine(node.Expression, node.CloseParenToken);

            _ = context.ReformatBoundary(
                node.OpenParenToken,
                node.Expression,
                BoundaryLayout.Structural(
                    parenIndent + 1,
                    breakRequired: multiline ? !aligned : closerBreak
                )
            );

            bool close =
                multiline
                || closerBreak
                || !context.OnSameLine(node.OpenParenToken, expressionStart);

            _ = context.ReformatBoundary(
                node.Expression,
                node.CloseParenToken,
                BoundaryLayout.Structural(parenIndent, breakRequired: close)
            );
        }
        else
        {
            bool separate =
                multiline
                || !context.OnSameLine(node.SwitchKeyword, expressionStart);

            _ = context.ReformatBoundary(
                node.SwitchKeyword,
                node.Expression,
                BoundaryLayout.Structural(
                    indent + (separate ? 1u : 0u),
                    breakRequired: multiline
                )
            );
        }

        ReformatBody(node, context, indent);

        if (hasParens
            && context.OnSameLine(node.SwitchKeyword, node.OpenParenToken)
            && context.OnSameLine(node.OpenParenToken, expressionStart)
            && !(
                leading
                && context.FollowsNarrowLeftPart(expressionStart)
            )
            && context.IsMaxLineLengthExceeded(node.GetFirstToken())
        )
        {
            _ = context.ReformatBoundary(
                node.OpenParenToken,
                node.Expression,
                BoundaryLayout.Structural(indent + 1, breakRequired: true)
            );

            _ = context.ReformatBoundary(
                node.Expression,
                node.CloseParenToken,
                BoundaryLayout.Structural(indent, breakRequired: true)
            );
        }
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        SwitchStatementSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.ApplyGuardedParentheses(
            parent,
            child,
            parent.SwitchKeyword,
            parent.OpenParenToken,
            parent.CloseParenToken,
            child.Kind()
                is SyntaxKind.OpenBraceToken
                or SyntaxKind.CloseBraceToken
                or SyntaxKind.OpenParenToken
                or SyntaxKind.CloseParenToken
                ? (parent, 0u)
                : context.GetDefaultChildBaseline(parent, child)
        );

    private static void ReformatBody(SwitchStatementSyntax node, FormatContext context, uint indent)
    {
        SyntaxNodeOrToken headerEnd =
            node.CloseParenToken.RawKind != 0
                ? node.CloseParenToken
                : node.Expression;

        _ = context.ReformatBoundary(
            headerEnd,
            node.OpenBraceToken,
            BoundaryLayout.Structural(indent, breakRequired: true)
        );

        if (node.Sections.Count == 0)
        {
            bool multiline = !context.OnSameLine(node.OpenBraceToken, node.CloseBraceToken);

            _ = context.ReformatBoundary(
                node.OpenBraceToken,
                node.CloseBraceToken,
                BoundaryLayout.EmptyBlock(indent, indent + 1, breakRequired: multiline)
            );

            return;
        }

        _ = context.ReformatBoundary(
            node.OpenBraceToken,
            node.Sections[0],
            BoundaryLayout.BlockStart(indent + 1)
        );

        _ = context.ReformatBoundaries(
            node.Sections,
            BoundaryLayout.BetweenStatements(indent + 1)
        );

        _ = context.ReformatSectionGaps(node.Sections);

        _ = context.ReformatBoundary(
            node.Sections[node.Sections.Count - 1],
            node.CloseBraceToken,
            BoundaryLayout.BlockEnd(indent, indent + 1)
        );
    }
}
