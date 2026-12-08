using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Places the using statement's keywords, parentheses, resource start and embedded statement.</summary>
/// <example>With statement level 2 and default options:
/// <code>
/// // Before:
///         await
///             using (var a = A()) a.M();
/// // After:
///         await using (var a = A())
///             a.M();
/// // Before:
///         using (var a = A())
///             using (var b = B())
///             {
///             }
/// // After (Changed = true; the nested using places its own body):
///         using (var a = A())
///         using (var b = B())
///         {
///         }
/// // Before:
///         using (a
///             ?? b) a.M();
/// // After (Changed = true; the resource interior is unchanged):
///         using (
///             a
///             ?? b
///         )
///             a.M();
/// </code>
/// </example>
internal sealed class UsingStatementFormatter : SyntaxFormatter<UsingStatementSyntax>
{
    internal static UsingStatementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(UsingStatementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.UsingKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                    _ when left.Is(node.Expression) => InlineSeparator.None,
                    _ when left.Is(node.Declaration) => InlineSeparator.None,
                    _ when left.Is(node.CloseParenToken) => InlineSeparator.Space,
                    _ when left.Is(node.AwaitKeyword) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(UsingStatementSyntax node, FormatContext context)
    {
        if (node.AwaitKeyword.IsKind(SyntaxKind.AwaitKeyword))
        {
            _ = context.JoinWhitespaceOnly(node.AwaitKeyword, node.UsingKeyword, InlineSeparator.Space);
        }

        _ = context.JoinWhitespaceOnly(node.UsingKeyword, node.OpenParenToken, InlineSeparator.Space);
    }

    protected override void ReformatLayout(UsingStatementSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        bool leading = context.IsLeading(node);
        bool multiline = context.WillBeMultiline((SyntaxNode?)node.Declaration ?? node.Expression!);
        SyntaxNode resource = (SyntaxNode?)node.Declaration ?? node.Expression!;
        uint keywordIndent = indent;
        SyntaxToken lineStart = node.GetFirstToken();

        if (node.AwaitKeyword.IsKind(SyntaxKind.AwaitKeyword))
        {
            if (!context.OnSameLine(node.AwaitKeyword, node.UsingKeyword))
            {
                keywordIndent++;
                leading = true;
                lineStart = node.UsingKeyword;
            }

            _ = context.ReformatBoundary(
                node.AwaitKeyword,
                node.UsingKeyword,
                BoundaryLayout.Structural(keywordIndent, breakRequired: false)
            );
        }

        SyntaxToken operandStart = resource.GetFirstToken();
        bool openerInline = context.OnSameLine(node.UsingKeyword, node.OpenParenToken);
        uint parenIndent = keywordIndent + (openerInline ? 0u : 1u);
        bool closerBreak = !context.OnSameLine(resource, node.CloseParenToken);

        bool aligned =
            leading
            && context.StartsOneIndentLevelAfter(operandStart, lineStart)
            && context.CanAlignInParenthesizedHeader(resource);

        _ = context.ReformatBoundary(
            node.UsingKeyword,
            node.OpenParenToken,
            BoundaryLayout.Structural(parenIndent, breakRequired: false)
        );

        multiline |=
            !openerInline
            && context.OnSameLine(node.OpenParenToken, operandStart)
            && context.IsMaxLineLengthExceeded(node.OpenParenToken);

        _ = context.ReformatBoundary(
            node.OpenParenToken,
            resource,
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
            resource,
            node.CloseParenToken,
            BoundaryLayout.Structural(parenIndent, breakRequired: closerSeparated)
        );

        uint bodyIndent =
            node.Statement is BlockSyntax or UsingStatementSyntax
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
            && context.IsMaxLineLengthExceeded(node.OpenParenToken)
        )
        {
            _ = context.ReformatBoundary(
                node.OpenParenToken,
                resource,
                BoundaryLayout.Structural(parenIndent + 1, breakRequired: true)
            );

            _ = context.ReformatBoundary(
                resource,
                node.CloseParenToken,
                BoundaryLayout.Structural(parenIndent, breakRequired: true)
            );
        }
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        UsingStatementSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.ApplyGuardedParentheses(
            parent,
            child,
            parent.UsingKeyword,
            parent.OpenParenToken,
            parent.CloseParenToken,
            child.Kind() switch
            {
                SyntaxKind.OpenParenToken
                or SyntaxKind.CloseParenToken
                or SyntaxKind.UsingStatement
                    => (parent, 0u),

                SyntaxKind.VariableDeclaration => (parent, context.IsLineLeading(child) ? 1u : 0u),
                _ => context.GetDefaultChildBaseline(parent, child)
            },
            parent.AwaitKeyword
        );
}
