using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Places the do statement's embedded statement, trailing <c>while</c>, parentheses, condition start and.</summary>
/// <example>With statement level 2 and default options:
/// <code>
/// // Before:
///         do { } while
///             (a)
///                 ;
/// // After:
///         do
///         { }
///         while (a);
/// // Before:
///         do continue; while // keep
///             (a
///                 &amp;&amp; b) // keep
///                 ;
/// // After (Changed = true; the condition interior is unchanged):
///         do
///             continue;
///         while // keep
///             (
///                 a
///                 &amp;&amp; b
///             ) // keep
///         ;
/// </code>
/// </example>
internal sealed class DoStatementFormatter : SyntaxFormatter<DoStatementSyntax>
{
    internal static DoStatementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(DoStatementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    // do; takes no space before an empty statement.
                    _
                        when
                            left.Is(node.DoKeyword)
                            && right.IsKind(SyntaxKind.EmptyStatement)
                        => InlineSeparator.None,

                    _ when left.Is(node.DoKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.WhileKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                    _ when left.Is(node.Condition) => InlineSeparator.None,
                    _ when left.Is(node.CloseParenToken) => InlineSeparator.None,
                    _ when left.Is(node.Statement) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(DoStatementSyntax node, FormatContext context)
    {
        _ = context.JoinWhitespaceOnly(node.WhileKeyword, node.OpenParenToken, InlineSeparator.Space);
        _ = context.JoinWhitespaceOnly(node.CloseParenToken, node.SemicolonToken, InlineSeparator.None);
    }

    protected override void ReformatLayout(DoStatementSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        bool leading = true;
        bool multiline = context.WillBeMultiline(node.Condition);

        uint bodyIndent =
            node.Statement is BlockSyntax
                ? indent
                : indent + 1;

        _ = context.ReformatBoundary(
            node.DoKeyword,
            node.Statement,
            BoundaryLayout.Structural(bodyIndent, breakRequired: true)
        );

        _ = context.ReformatBoundary(
            node.Statement,
            node.WhileKeyword,
            BoundaryLayout.Structural(indent, breakRequired: true)
        );

        SyntaxToken operandStart = node.Condition.GetFirstToken();
        bool openerInline = context.OnSameLine(node.WhileKeyword, node.OpenParenToken);
        uint parenIndent = indent + (openerInline ? 0u : 1u);
        bool closerBreak = !context.OnSameLine(node.Condition, node.CloseParenToken);

        bool aligned =
            leading
            && context.StartsOneIndentLevelAfter(operandStart, node.WhileKeyword)
            && context.CanAlignInParenthesizedHeader(node.Condition);

        _ = context.ReformatBoundary(
            node.WhileKeyword,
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

        _ = context.ReformatBoundary(
            node.CloseParenToken,
            node.SemicolonToken,
            BoundaryLayout.Structural(indent, breakRequired: false)
        );

        if (openerInline
            && context.OnSameLine(node.OpenParenToken, operandStart)
            && !(
                leading
                && context.FollowsNarrowLeftPart(operandStart)
            )
            && context.IsMaxLineLengthExceeded(node.WhileKeyword, node)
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
        DoStatementSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.ApplyGuardedParentheses(
            parent,
            child,
            parent.WhileKeyword,
            parent.OpenParenToken,
            parent.CloseParenToken,
            child.Kind()
                is SyntaxKind.OpenParenToken
                or SyntaxKind.CloseParenToken
                or SyntaxKind.WhileKeyword
                or SyntaxKind.SemicolonToken
                ? (parent, 0u)
                : context.GetDefaultChildBaseline(parent, child)
        );
}
