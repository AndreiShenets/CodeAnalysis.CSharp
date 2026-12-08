using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Formats field-owned header, terminator and attribute boundaries, then applies header width
/// reductions from right to left: the whole declaration start, then modifiers one by one, remeasuring
/// after each move and stopping when the header lines fit. The first modifier never moves.
/// The containing type owns the first field start; attribute lists and variable declarations retain
/// their interior formatting.
/// </summary>
/// <example>At field baseline 1 with max_line_length = 20:
/// <code>
/// // Before:
/// class C
/// {
///     public static readonly int Value;
/// }
/// // After ("public static" fits, so static stays):
/// class C
/// {
///     public static
///         readonly
///         int Value;
/// }
/// // Before and after (unchanged: compact boundaries preserve inline spacing):
/// class C
/// {
///     [System.Obsolete] public   int Value  ;
/// }
/// </code></example>
internal sealed class FieldDeclarationFormatter : SyntaxFormatter<FieldDeclarationSyntax>
{
    internal static FieldDeclarationFormatter Instance { get; } = new();

    protected override void ReformatLayout(FieldDeclarationSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);
        bool declarationWillBeMultiline = context.WillBeMultiline(node.Declaration);

        ReformatStructure(node, context, indentCount, declarationWillBeMultiline);

        // Declarator chopping and initializer splits belong to their own owners; when they suffice, header moves wait.
        if (node.Modifiers.Count == 0
            || context.FitsAfterDeclaratorSplits(node.Declaration, node, indentCount)
        )
        {
            return;
        }

        if (
            CanWrap(
                node,
                context,
                node.Declaration.GetFirstToken(),
                indentCount
            )
        )
        {
            _ =
                ReformatBreakBefore(
                    context,
                    node.Modifiers.Last(),
                    node.Declaration,
                    indentCount
                );

            ReformatStructure(node, context, indentCount, declarationWillBeMultiline);
        }

        for (int index = node.Modifiers.Count - 1; index > 0; index--)
        {
            if (!CanWrap(node, context, node.Modifiers[index], indentCount))
            {
                continue;
            }

            _ =
                ReformatBreakBefore(
                    context,
                    node.Modifiers[index - 1],
                    node.Modifiers[index],
                    indentCount
                );

            ReformatStructure(node, context, indentCount, declarationWillBeMultiline);
        }
    }

    private static void ReformatStructure(
        FieldDeclarationSyntax node,
        FormatContext context,
        uint indentCount,
        bool declarationWillBeMultiline
    )
    {
        _ = context.ReformatBoundaries(
            [.. node.Modifiers, node.Declaration],
            BoundaryLayout.Structural(indentCount + 1, breakRequired: false)
        );

        _ = context.ReformatBoundaries(
            [node.Declaration, node.SemicolonToken],
            BoundaryLayout.Structural(indentCount, breakRequired: false)
        );

        _ = context.ReformatAttributeSequence(
            node,
            indentCount,
            declarationWillBeMultiline
            || context.HasBreakBetweenDirectParts(
                node,
                node.Modifiers.Count > 0
                    ? node.Modifiers[0]
                    : node.Declaration.GetFirstToken(),
                node.SemicolonToken
            )
        );
    }

    private static bool CanWrap(FieldDeclarationSyntax node, FormatContext context, SyntaxToken first, uint indentCount)
    {
        if (!context.OnSameLine(first.GetPreviousToken(), first)
            || !context.IsMaxLineLengthExceeded(first, node)
            || context.FollowsNarrowLeftPart(first)
        )
        {
            return false;
        }

        uint lineIndentCount =
            indentCount
            + (
                context.OnSameLine(node.Modifiers[0], first)
                    ? 0u
                    : 1u
            );

        return context.IsMaxLineLengthExceeded(first, node, lineIndentCount);
    }

    private static bool ReformatBreakBefore(
        FormatContext context,
        SyntaxNodeOrToken previous,
        SyntaxNodeOrToken next,
        uint indentCount
    ) =>
        context.ReformatBoundaries(
            [previous, next],
            BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: true)
        );

    protected override void NormalizeInlineSpacing(FieldDeclarationSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        FieldDeclarationSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Declaration) => InlineSeparator.None,
            _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when right.Is(node.Declaration) => InlineSeparator.Space,
            _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
            _ => null
        };
}
