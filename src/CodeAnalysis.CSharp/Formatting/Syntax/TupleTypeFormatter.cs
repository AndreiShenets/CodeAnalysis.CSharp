using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of tuple type syntax.</summary>
/// <example>At field level 1 and max_line_length = 27:
/// <code>
/// // Before:
///     (int First,
///
///         long Second
///     , string Third) values;
///     (int First, long Second)
///         value;
/// // After:
///     (
///         int First,
///         long Second,
///         string Third
///     ) values;
///     (
///         int First,
///         long Second
///     )
///         value;
/// // Before and after (unchanged):
///     ( int ,  long ) spaced;
/// </code></example>
internal sealed class TupleTypeFormatter : SyntaxFormatter<TupleTypeSyntax>
{
    internal static TupleTypeFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(TupleTypeSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                    _ when left.IsIn(node.Elements) => InlineSeparator.None,
                    _ when left.IsSeparatorOf(node.Elements) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(TupleTypeSyntax node, FormatContext context) =>
        context.JoinListCommas(node.Elements);

    protected override void ReformatLayout(TupleTypeSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node.CloseParenToken);

        bool expanded =
            context.IsAuthoredMultiline(
                node.OpenParenToken,
                node.Elements.GetWithSeparators(),
                node.CloseParenToken,
                includeWidth: true
            )
            || (
                node.Elements.Count >= 3
                && context.IsSyntaxWidthExceeded(node.OpenParenToken, node.CloseParenToken, CompactTextLimit)
            );

        _ = context.ReformatSeparatedList(
            node.OpenParenToken,
            node.Elements.GetWithSeparators(),
            node.CloseParenToken,
            indentCount,
            expanded
        );

        if (!expanded && ExceedsWidth(node, context))
        {
            _ = context.ReformatSeparatedList(
                node.OpenParenToken,
                node.Elements.GetWithSeparators(),
                node.CloseParenToken,
                indentCount,
                expanded: true
            );
        }
    }

    protected override bool WillBeMultiline(TupleTypeSyntax node, FormatContext context, bool includeWidth) =>
        context.IsAuthoredMultiline(
            node.OpenParenToken,
            node.Elements.GetWithSeparators(),
            node.CloseParenToken,
            includeWidth
        )
        || (
            node.Elements.Count >= 3
            && context.IsSyntaxWidthExceeded(node.OpenParenToken, node.CloseParenToken, CompactTextLimit)
        )
        || (includeWidth && ExceedsWidth(node, context));

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        TupleTypeSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() switch
        {
            SyntaxKind.CloseParenToken => (context.GetLineLeadingToken(parent.OpenParenToken), 0u),

            _
                when
                    child.IsNode
                    || child.IsKind(SyntaxKind.CommaToken)
                => (context.GetLineLeadingToken(parent.OpenParenToken), 1u),

            _ => context.GetDefaultChildBaseline(parent, child)
        };

    private const uint CompactTextLimit = 50;

    private static bool ExceedsWidth(TupleTypeSyntax node, FormatContext context)
    {
        return context.OnSameLine(node.OpenParenToken, node.CloseParenToken)
            && context.IsMaxLineLengthExceeded(node.OpenParenToken)
            && !context.FitsAfterFollowingReduction(node, node.OpenParenToken);
    }
}
