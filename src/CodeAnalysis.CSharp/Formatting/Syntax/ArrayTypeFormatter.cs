using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of array type syntax.</summary>
/// <example>At field level 1:
/// <code>
/// // Before:
///     System.Tuple&lt;int&gt;
///     []
///
///     [,] first;
///     int // keep
///     [] second;
/// // After:
///     System.Tuple&lt;int&gt;[][,] first;
///     int // keep
///         [] second;
/// // Before and after (unchanged):
///     int [] [,] spaced;
/// </code></example>
internal sealed class ArrayTypeFormatter : SyntaxFormatter<ArrayTypeSyntax>
{
    internal static ArrayTypeFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ArrayTypeSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.ElementType) => InlineSeparator.None,
                    _ when left.IsIn(node.RankSpecifiers) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void Join(ArrayTypeSyntax node, FormatContext context)
    {
        SyntaxNodeOrToken previous = node.ElementType;

        foreach (ArrayRankSpecifierSyntax rank in node.RankSpecifiers)
        {
            _ = context.JoinWhitespaceOnly(previous, rank, InlineSeparator.None);
            previous = rank;
        }
    }

    protected override void ReformatLayout(ArrayTypeSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node) + 1;
        SyntaxNodeOrToken previous = node.ElementType;

        foreach (ArrayRankSpecifierSyntax rank in node.RankSpecifiers)
        {
            _ = context.PlaceHeaderBoundary(previous, rank, indentCount);
            previous = rank;
        }
    }

    protected override bool WillBeMultiline(ArrayTypeSyntax node, FormatContext context, bool includeWidth)
    {
        SyntaxNodeOrToken previous = node.ElementType;

        foreach (ArrayRankSpecifierSyntax rank in node.RankSpecifiers)
        {
            if (context.StaysSeparated(previous, rank) || context.WillBeMultiline(rank, includeWidth))
            {
                return true;
            }

            previous = rank;
        }

        return context.WillBeMultiline(node.ElementType, includeWidth);
    }
}
