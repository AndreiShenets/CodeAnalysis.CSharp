using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of list pattern syntax.</summary>
/// <example>At baseline 3 with four-space indentation:
/// <code>
/// // Before:
///             [1
///             , .. var rest
///
///             ]
///
///             items
/// // After:
///             [
///                 1,
///                 .. var rest
///             ]
///                 items
/// // Before and after (unchanged):
///             [1, ..] items
/// </code></example>
internal sealed class ListPatternFormatter
    : SyntaxFormatter<ListPatternSyntax>
{
    internal static ListPatternFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ListPatternSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _
                        when
                            left.IsSeparatorOf(node.Patterns)
                            && right.IsIn(node.Patterns)
                        => InlineSeparator.Space,

                    _ when left.Is(node.OpenBracketToken) => InlineSeparator.None,
                    _ when left.IsIn(node.Patterns) => InlineSeparator.None,
                    _ when left.Is(node.CloseBracketToken) => InlineSeparator.Space,
                    _ when right.Is(node.CloseBracketToken) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void Join(ListPatternSyntax node, FormatContext context) =>
        context.JoinListCommas(node.Patterns);

    protected override void ReformatLayout(ListPatternSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);

        bool expanded = ListWillExpand(node, context, includeWidth: true);

        _ = context.ReformatSeparatedList(
            node.OpenBracketToken,
            node.Patterns.GetWithSeparators(),
            node.CloseBracketToken,
            indentCount,
            expanded && node.Patterns.Count > 0
        );

        if (node.Designation is { } designation)
        {
            _ = context.ReformatBoundary(
                node.CloseBracketToken,
                designation,
                BoundaryLayout.Structural(indentCount + 1, breakRequired: false)
            );
        }
    }

    protected override bool WillBeMultiline(ListPatternSyntax node, FormatContext context, bool includeWidth) =>
        ListWillExpand(node, context, includeWidth)
        || (
            node.Designation is { } designation
            && !context.OnSameLine(node.CloseBracketToken, designation)
        );

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ListPatternSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child == parent.CloseBracketToken
            ? (parent, 0u)
            : context.GetDefaultChildBaseline(parent, child);

    private const uint CompactTextLimit = 50;

    private static bool ListWillExpand(ListPatternSyntax node, FormatContext context, bool includeWidth) =>
        context.IsAuthoredMultiline(
            node.OpenBracketToken,
            node.Patterns.GetWithSeparators(),
            node.CloseBracketToken,
            includeWidth
        )
        || (
            node.Patterns.Count > 0
            && (
                context.IsSyntaxWidthExceeded(node.OpenBracketToken, node.CloseBracketToken, CompactTextLimit)
                || node.Patterns
                    .Any(entry => context.WillBeMultiline(entry, includeWidth))
                || (
                    includeWidth
                    && context.IsMaxLineLengthExceeded(node.OpenBracketToken)
                )
            )
        );
}
