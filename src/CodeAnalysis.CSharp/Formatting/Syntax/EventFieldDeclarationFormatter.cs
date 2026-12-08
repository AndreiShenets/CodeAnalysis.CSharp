using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Formats event-field-owned header, terminator and attribute boundaries, then applies header width
/// reductions from right to left: the whole declaration start, the event keyword, then modifiers one by
/// one, remeasuring after each move and stopping when the header lines fit. The first header component
/// never moves. The containing type owns the first event-field start; attribute lists and variable
/// declarations retain their interior formatting.
/// </summary>
/// <example>At event-field baseline 1 with max_line_length = 20:
/// <code>
/// // Before:
/// class C
/// {
///     public static event D E;
/// }
/// // After ("public static" fits, so static stays):
/// class C
/// {
///     public static
///         event
///         D E;
/// }
/// // Before and after (unchanged: compact boundaries preserve inline spacing):
/// class C
/// {
///     [System.Obsolete] public   event System.Action E  ;
/// }
/// </code></example>
internal sealed class EventFieldDeclarationFormatter : SyntaxFormatter<EventFieldDeclarationSyntax>
{
    internal static EventFieldDeclarationFormatter Instance { get; } = new();

    protected override void ReformatLayout(EventFieldDeclarationSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);

        ReformatStructure(node, context, indentCount);

        // Declarator chopping and initializer splits belong to their own owners; when they suffice, header moves wait.
        if (context.FitsAfterDeclaratorSplits(node.Declaration, node, indentCount))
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
                ReformatBreakBefore(context, node.EventKeyword, node.Declaration, indentCount);

            ReformatStructure(node, context, indentCount);
        }

        if (node.Modifiers.Count > 0
            && CanWrap(node, context, node.EventKeyword, indentCount)
        )
        {
            _ =
                ReformatBreakBefore(
                    context,
                    node.Modifiers[node.Modifiers.Count - 1],
                    node.EventKeyword,
                    indentCount
                );

            ReformatStructure(node, context, indentCount);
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

            ReformatStructure(node, context, indentCount);
        }
    }

    private static void ReformatStructure(EventFieldDeclarationSyntax node, FormatContext context, uint indentCount)
    {
        _ = context.ReformatBoundaries(
            [
                .. node.Modifiers,
                node.EventKeyword,
                node.Declaration
            ],
            BoundaryLayout.Structural(indentCount + 1, breakRequired: false)
        );

        _ = context.ReformatBoundaries(
            [node.Declaration, node.SemicolonToken],
            BoundaryLayout.Structural(indentCount, breakRequired: false)
        );

        _ = context.ReformatAttributeSequence(node, indentCount);
    }

    private static SyntaxToken GetFirstHeaderToken(EventFieldDeclarationSyntax node) =>
        node.Modifiers.Count > 0
            ? node.Modifiers[0]
            : node.EventKeyword;

    private static bool CanWrap(
        EventFieldDeclarationSyntax node,
        FormatContext context,
        SyntaxToken first,
        uint indentCount
    )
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
                context.OnSameLine(GetFirstHeaderToken(node), first)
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

    protected override void NormalizeInlineSpacing(EventFieldDeclarationSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        EventFieldDeclarationSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.EventKeyword) => InlineSeparator.Space,
            _ when left.Is(node.Declaration) => InlineSeparator.None,
            _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
            _ when right.Is(node.EventKeyword) => InlineSeparator.Space,
            _ => null
        };
}
