using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of positional pattern clause syntax.</summary>
/// <example>At baseline 3 with four-space indentation:
/// <code>
/// // Before:
///             Point(X: 1
///
///             , Y: 2)
/// // After:
///             Point(
///                 X: 1,
///                 Y: 2
///             )
/// // Before and after (unchanged):
///             Point(1, 2)
/// </code></example>
internal sealed class PositionalPatternClauseFormatter : SyntaxFormatter<PositionalPatternClauseSyntax>
{
    internal static PositionalPatternClauseFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(PositionalPatternClauseSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                    _ when left.IsIn(node.Subpatterns) => InlineSeparator.None,
                    _ when left.IsSeparatorOf(node.Subpatterns) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(PositionalPatternClauseSyntax node, FormatContext context) =>
        context.JoinListCommas(node.Subpatterns);

    protected override void ReformatLayout(PositionalPatternClauseSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);

        bool expanded =
            WillBeMultiline(node, context, includeWidth: true);

        _ = context.ReformatSeparatedList(
            node.OpenParenToken,
            node.Subpatterns.GetWithSeparators(),
            node.CloseParenToken,
            indentCount,
            expanded && node.Subpatterns.Count > 0
        );
    }

    protected override bool WillBeMultiline(
        PositionalPatternClauseSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.IsAuthoredMultiline(
            node.OpenParenToken,
            node.Subpatterns.GetWithSeparators(),
            node.CloseParenToken,
            includeWidth
        )
        || (
            node.Subpatterns.Count > 0
            && (
                ExceedsCompactWidth(node, context)
                || node.Subpatterns.Any(entry => context.WillBeMultiline(entry, includeWidth))
            )
        );

    private static bool ExceedsCompactWidth(PositionalPatternClauseSyntax node, FormatContext context) =>
        node.Parent is RecursivePatternSyntax {
            PropertyPatternClause: null or { Subpatterns.Count: 0 }
        } recursive
            ? context.IsSyntaxWidthExceeded(
                recursive.GetFirstToken(),
                recursive.GetLastToken(),
                CompactTextLimit
            )
            : context.IsSyntaxWidthExceeded(node.OpenParenToken, node.CloseParenToken, CompactTextLimit);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        PositionalPatternClauseSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child == parent.CloseParenToken
            ? (parent, 0u)
            : context.GetDefaultChildBaseline(parent, child);

    private const uint CompactTextLimit = 50;
}
