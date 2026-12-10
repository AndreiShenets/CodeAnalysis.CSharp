using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Formats the <c>switch</c> keyword, braces, arm starts and commas at the expression baseline B. A nonempty
/// body always chops: <c>{</c> and <c>}</c> start their own lines at B and each arm at B + 1. Whitespace-only
/// breaks before commas join; a trailing comma is kept. A blank line separates a multiline arm from its
/// neighbors; other authored gaps between arms are preserved, brace-edge gaps removed. After a governing
/// expression that will be multiline, <c>switch</c> and <c>{</c> start their own lines at B + 1. A
/// <c>switch</c> separated from a single-line governing expression also stays on its own line at B + 1. In
/// both cases the braces and arms follow it one level in, as <c>with</c> does; a separated empty body loses
/// its gaps. An empty body otherwise keeps its shape. Governing-expression and arm interiors stay with their
/// owners.
/// </summary>
/// <example>At baseline 2:
/// <code>
/// // Before:
///         x switch { 1 =&gt; "a", _ =&gt; "b" }
/// // After:
///         x switch
///         {
///             1 =&gt; "a",
///             _ =&gt; "b"
///         }
/// // Before:
///         x
///             switch
///         {
///
///         }
/// // After (with default asca_dotnet_format_compatibility = true):
///         x
///             switch
///         {
///         }
/// // Before and after (unchanged):
///         x switch { }
/// </code></example>
internal sealed class SwitchExpressionFormatter : SyntaxFormatter<SwitchExpressionSyntax>
{
    internal static SwitchExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(SwitchExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        SwitchExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.GoverningExpression) => InlineSeparator.Space,
            _ when left.Is(node.SwitchKeyword) => InlineSeparator.Space,
            _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
            _ when left.IsSeparatorOf(node.Arms) => InlineSeparator.Space,
            _ when right.IsSeparatorOf(node.Arms) => InlineSeparator.None,
            _ when right.Is(node.CloseBraceToken) => InlineSeparator.Space,
            _ => null
        };

    protected override void Join(SwitchExpressionSyntax node, FormatContext context) =>
        context.JoinListCommas(node.Arms);

    protected override void ReformatLayout(SwitchExpressionSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);
        bool governingMultiline = context.WillBeMultiline(node.GoverningExpression);
        bool keywordSeparated = !context.OnSameLine(node.GoverningExpression, node.SwitchKeyword);
        bool moveKeyword = governingMultiline || keywordSeparated;
        uint keywordIndent = moveKeyword ? indentCount + 1 : indentCount;

        uint bodyIndent =
            moveKeyword
            && !context.Options.DotnetFormatCompatibility
                ? indentCount + 1
                : indentCount;

        int armCount = node.Arms.Count;
        bool[] multiline = new bool[armCount];

        for (int index = 0; index < armCount; index++)
        {
            SwitchExpressionArmSyntax arm = node.Arms[index];

            SyntaxNodeOrToken following =
                index + 1 < armCount
                    ? node.Arms[index + 1]
                    : node.CloseBraceToken;

            bool isolated =
                context.IsLeading(arm)
                && !context.OnSameLine(arm, following);

            multiline[index] = context.WillBeMultiline(arm, includeWidth: isolated);
        }

        if (moveKeyword)
        {
            _ = context.ReformatBoundary(
                node.GoverningExpression,
                node.SwitchKeyword,
                BoundaryLayout.Structural(keywordIndent, breakRequired: true)
            );
        }

        _ = context.ReformatBoundary(
            node.SwitchKeyword,
            node.OpenBraceToken,
            BoundaryLayout.Structural(
                bodyIndent,
                breakRequired: moveKeyword || armCount > 0
            )
        );

        if (armCount == 0)
        {
            _ = context.ReformatBoundary(
                node.OpenBraceToken,
                node.CloseBraceToken,
                BoundaryLayout.Structural(bodyIndent, breakRequired: false)
                    .WithCommentIndent(bodyIndent + 1)
            );

            return;
        }

        ReformatArms(node, context, bodyIndent, multiline);
    }

    protected override bool WillBeMultiline(SwitchExpressionSyntax node, FormatContext context, bool includeWidth) =>
        node.Arms.Count > 0
        || context.IsMultilineByDirectParts(node, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        SwitchExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() switch
        {
            SyntaxKind.SwitchKeyword => (parent, context.IsLineLeading(child) ? 1u : 0u),

            SyntaxKind.OpenBraceToken
            or SyntaxKind.CloseBraceToken
                => !context.Options.DotnetFormatCompatibility
                    && context.IsLineLeading(parent.SwitchKeyword)
                        ? (parent.SwitchKeyword, 0u)
                        : (parent, 0u),

            SyntaxKind.SwitchExpressionArm
            or SyntaxKind.CommaToken
                => (parent.OpenBraceToken, 1u),

            _ => context.GetDefaultChildBaseline(parent, child)
        };

    private static void ReformatArms(
        SwitchExpressionSyntax node,
        FormatContext context,
        uint indentCount,
        bool[] multiline
    )
    {
        SeparatedSyntaxList<SwitchExpressionArmSyntax> arms = node.Arms;

        _ = context.ReformatBoundary(
            node.OpenBraceToken,
            arms[0],
            BoundaryLayout.BlockStart(indentCount + 1)
        );

        for (int index = 0; index < arms.SeparatorCount; index++)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            SyntaxToken comma = arms.GetSeparator(index);

            _ = context.ReformatBoundary(
                arms[index],
                comma,
                BoundaryLayout.Attached(indentCount + 1, breakRequired: false)
            );

            if (index + 1 >= arms.Count)
            {
                continue;
            }

            SwitchExpressionArmSyntax following = arms[index + 1];

            _ = context.ReformatBoundary(
                comma,
                following,
                BoundaryLayout.BetweenStatements(indentCount + 1)
            );

            if (multiline[index] || multiline[index + 1])
            {
                _ = context.EnsureBlankLines(comma, following);
            }
        }

        SyntaxNodeOrToken last =
            arms.SeparatorCount == arms.Count
                ? arms.GetSeparator(arms.SeparatorCount - 1)
                : arms[arms.Count - 1];

        _ = context.ReformatBoundary(
            last,
            node.CloseBraceToken,
            BoundaryLayout.BlockEnd(indentCount, indentCount + 1)
        );
    }
}
