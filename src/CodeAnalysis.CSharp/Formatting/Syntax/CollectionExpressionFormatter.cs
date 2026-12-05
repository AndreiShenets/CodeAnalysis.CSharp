using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="CollectionExpressionSyntax"/>.</summary>
/// <example>At baseline 2 with four-space indentation:
/// <code>
/// // Before:
///         [1, 2
///         , 3
///
///         ]
/// // After:
///         [
///             1,
///             2,
///             3
///         ]
/// // Before and after (unchanged):
///         [1, 2]
/// </code></example>
internal sealed class CollectionExpressionFormatter : SyntaxFormatter<CollectionExpressionSyntax>
{
    internal static CollectionExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(CollectionExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    protected override void Join(CollectionExpressionSyntax node, FormatContext context) =>
        context.JoinListCommas(node.Elements);

    protected override void ReformatLayout(CollectionExpressionSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        bool expanded = WillBeMultiline(node, context, includeWidth: true);

        _ = context.ReformatSeparatedList(
            node.OpenBracketToken,
            node.Elements.GetWithSeparators(),
            node.CloseBracketToken,
            indent,
            expanded
        );
    }

    protected override bool WillBeMultiline(CollectionExpressionSyntax node, FormatContext context, bool includeWidth) =>
        context.IsAuthoredMultiline(
            node.OpenBracketToken,
            node.Elements.GetWithSeparators(),
            node.CloseBracketToken,
            includeWidth
        )
        || (
            node.Elements.Count > 0
            && (
                ExceedsCompactWidth(node, context)
                || (
                    includeWidth
                    && (
                        context.IsMaxLineLengthExceeded(node.OpenBracketToken)
                        || (
                            context.IsMultiline(node)
                            && context.IsJoinedMaxLineLengthExceeded(node.OpenBracketToken, node.CloseBracketToken)
                        )
                    )
                )
            )
        );

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        CollectionExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child) ??
        (child.Kind() switch
        {
            SyntaxKind.CloseBracketToken => (parent, 0u),
            _ => context.GetDefaultChildBaseline(parent, child)
        });

    private static bool ExceedsCompactWidth(CollectionExpressionSyntax node, FormatContext context) =>
        context.IsMultiline(node)
            ? context.IsJoinedSyntaxWidthExceeded(node.OpenBracketToken, node.CloseBracketToken, 50)
            : context.IsSyntaxWidthExceeded(node.OpenBracketToken, node.CloseBracketToken, 50);

    private static InlineSeparator? InlineSeparatorFor(
        CollectionExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.IsSeparatorOf(node.Elements) && right.IsIn(node.Elements) => InlineSeparator.Space,
            _ when left.Is(node.OpenBracketToken) => InlineSeparator.None,
            _ when left.IsIn(node.Elements) => InlineSeparator.None,
            _ when right.Is(node.CloseBracketToken) => InlineSeparator.None,
            _ => null
        };
}
