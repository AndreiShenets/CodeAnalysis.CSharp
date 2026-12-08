using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of property pattern clause syntax.</summary>
/// <example>At baseline 3 with four-space indentation:
/// <code>
/// // Before:
///             { Name: "A"
///
///             , Age: &gt; 18 }
/// // After:
///             {
///                 Name: "A",
///                 Age: &gt; 18
///             }
/// // Before and after (unchanged):
///             { Age: &gt; 18 }
/// </code></example>
internal sealed class PropertyPatternClauseFormatter : SyntaxFormatter<PropertyPatternClauseSyntax>
{
    internal static PropertyPatternClauseFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(PropertyPatternClauseSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
                    _ when left.IsSeparatorOf(node.Subpatterns) => InlineSeparator.Space,
                    _ when right.IsSeparatorOf(node.Subpatterns) => InlineSeparator.None,
                    _ when right.Is(node.CloseBraceToken) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(PropertyPatternClauseSyntax node, FormatContext context) =>
        context.JoinListCommas(node.Subpatterns);

    protected override void ReformatLayout(PropertyPatternClauseSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);

        bool expanded =
            WillBeMultiline(node, context, includeWidth: true);

        _ = context.ReformatSeparatedList(
            node.OpenBraceToken,
            node.Subpatterns.GetWithSeparators(),
            node.CloseBraceToken,
            indentCount,
            expanded && node.Subpatterns.Count > 0
        );
    }

    protected override bool WillBeMultiline(
        PropertyPatternClauseSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.IsAuthoredMultiline(
            node.OpenBraceToken,
            node.Subpatterns.GetWithSeparators(),
            node.CloseBraceToken,
            includeWidth
        )
        || (
            node.Subpatterns.Count > 0
            && (
                ExceedsCompactWidth(node, context)
                || node.Subpatterns.Any(entry => context.WillBeMultiline(entry, includeWidth))
                || (
                    includeWidth
                    && context.IsMaxLineLengthExceeded(node.OpenBraceToken)
                )
            )
        );

    private static bool ExceedsCompactWidth(PropertyPatternClauseSyntax node, FormatContext context) =>
        node.Parent is RecursivePatternSyntax recursive
            ? context.IsSyntaxWidthExceeded(
                recursive.GetFirstToken(),
                recursive.GetLastToken(),
                CompactTextLimit
            )
            : context.IsSyntaxWidthExceeded(node.OpenBraceToken, node.CloseBraceToken, CompactTextLimit);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        PropertyPatternClauseSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child == parent.CloseBraceToken
            ? (parent, 0u)
            : context.GetDefaultChildBaseline(parent, child);

    private const uint CompactTextLimit = 50;
}
