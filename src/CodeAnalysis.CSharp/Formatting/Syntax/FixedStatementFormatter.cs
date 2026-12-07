using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Places the fixed statement's parentheses, declaration start and embedded statement.</summary>
/// <example>With statement level 2 and default options:
/// <code>
/// // Before:
///         fixed
///             (int* p = a) *p = 0;
/// // After:
///         fixed (int* p = a)
///             *p = 0;
/// // Before:
///         fixed (int* p = a)
///             fixed (int* q = b)
///             {
///             }
/// // After (Changed = true; the nested fixed places its own body):
///         fixed (int* p = a)
///         fixed (int* q = b)
///         {
///         }
/// // Before:
///         fixed (int* p = a,
///             q = b) *p = *q;
/// // After (Changed = true; the declaration interior is unchanged):
///         fixed (
///             int* p = a,
///             q = b
///         )
///             *p = *q;
/// </code>
/// </example>
internal sealed class FixedStatementFormatter
    : SyntaxFormatter<FixedStatementSyntax>
{
    internal static FixedStatementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(FixedStatementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.FixedKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                    _ when left.Is(node.Declaration) => InlineSeparator.None,
                    _ when left.Is(node.CloseParenToken) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(FixedStatementSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.FixedKeyword, node.OpenParenToken, InlineSeparator.Space);

    protected override void ReformatLayout(FixedStatementSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        bool leading = context.IsLeading(node);
        bool multiline = context.WillBeMultiline(node.Declaration);

        SyntaxToken operandStart = node.Declaration.GetFirstToken();
        bool openerInline = context.OnSameLine(node.FixedKeyword, node.OpenParenToken);
        uint parenIndent = indent + (openerInline ? 0u : 1u);
        bool closerBreak = !context.OnSameLine(node.Declaration, node.CloseParenToken);

        bool aligned =
            leading
            && context.StartsOneIndentLevelAfter(operandStart, node.FixedKeyword);

        _ = context.ReformatBoundary(
            node.FixedKeyword,
            node.OpenParenToken,
            BoundaryLayout.Structural(parenIndent, breakRequired: false)
        );

        multiline |=
            !openerInline
            && context.OnSameLine(node.OpenParenToken, operandStart)
            && context.IsMaxLineLengthExceeded(node.OpenParenToken);

        _ = context.ReformatBoundary(
            node.OpenParenToken,
            node.Declaration,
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
            node.Declaration,
            node.CloseParenToken,
            BoundaryLayout.Structural(parenIndent, breakRequired: closerSeparated)
        );

        uint bodyIndent =
            node.Statement is BlockSyntax or FixedStatementSyntax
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
                node.Declaration,
                BoundaryLayout.Structural(parenIndent + 1, breakRequired: true)
            );

            _ = context.ReformatBoundary(
                node.Declaration,
                node.CloseParenToken,
                BoundaryLayout.Structural(parenIndent, breakRequired: true)
            );
        }
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        FixedStatementSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.ApplyGuardedParentheses(
            parent,
            child,
            parent.FixedKeyword,
            parent.OpenParenToken,
            parent.CloseParenToken,
            child.Kind() switch
            {
                SyntaxKind.OpenParenToken
                or SyntaxKind.CloseParenToken
                or SyntaxKind.FixedStatement
                    => (parent, 0u),

                SyntaxKind.VariableDeclaration => (parent, context.IsLineLeading(child) ? 1u : 0u),
                _ => context.GetDefaultChildBaseline(parent, child)
            }
        );
}
