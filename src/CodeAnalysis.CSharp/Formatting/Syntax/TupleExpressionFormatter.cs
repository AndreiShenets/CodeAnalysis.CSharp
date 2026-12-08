using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="TupleExpressionSyntax"/>.</summary>
/// <example>At baseline 2 with four-space indentation:
/// <code>
/// // Before:
///         (first: 1,
///
///             second: 2
///         , third: 3)
/// // After:
///         (
///             first: 1,
///             second: 2,
///             third: 3
///         )
/// // Before and after (unchanged):
///         (first: 1, second: 2)
/// </code></example>
internal sealed class TupleExpressionFormatter : SyntaxFormatter<TupleExpressionSyntax>
{
    internal static TupleExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(TupleExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    protected override void Join(TupleExpressionSyntax node, FormatContext context) =>
        context.JoinListCommas(node.Arguments);

    protected override void ReformatLayout(TupleExpressionSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        bool expanded = WillBeMultiline(node, context, includeWidth: true);

        _ = context.ReformatSeparatedList(
            node.OpenParenToken,
            node.Arguments.GetWithSeparators(),
            node.CloseParenToken,
            indent,
            expanded
        );
    }

    protected override bool WillBeMultiline(TupleExpressionSyntax node, FormatContext context, bool includeWidth) =>
        context.IsAuthoredMultiline(
            node.OpenParenToken,
            node.Arguments.GetWithSeparators(),
            node.CloseParenToken,
            includeWidth
        )
        || HasOverlongArgument(node, context)
        || (
            node.Arguments.Count >= 3
            && ExceedsCompactWidth(node, context)
        );

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        TupleExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            child.Kind() switch
            {
                SyntaxKind.CloseParenToken => (parent, 0u),
                _ => context.GetDefaultChildBaseline(parent, child)
            }
        );

    private static bool HasOverlongArgument(TupleExpressionSyntax node, FormatContext context)
    {
        foreach (ArgumentSyntax argument in node.Arguments)
        {
            if (
                context.IsSyntaxWidthExceeded(
                    argument.GetFirstToken(),
                    argument.GetLastToken(),
                    50
                )
            )
            {
                return true;
            }
        }

        return false;
    }

    private static bool ExceedsCompactWidth(TupleExpressionSyntax node, FormatContext context) =>
        context.IsSyntaxWidthExceeded(node.OpenParenToken, node.CloseParenToken, 50);

    private static InlineSeparator? InlineSeparatorFor(
        TupleExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
            _ when left.IsIn(node.Arguments) => InlineSeparator.None,
            _ when left.IsSeparatorOf(node.Arguments) => InlineSeparator.Space,
            _ => null
        };
}
