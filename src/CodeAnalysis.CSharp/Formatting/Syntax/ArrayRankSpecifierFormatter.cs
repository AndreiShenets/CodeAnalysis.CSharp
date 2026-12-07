using System.Collections.Generic;
using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of array rank specifier syntax.</summary>
/// <example>At baseline 2 and max_line_length = 50:
/// <code>
/// // Before:
///         int[
///             ,
///         ]
///         int[, // keep
///         ,]
///         new int[2,
///             3]
///         new byte[headerLength + payloadLength]
/// // After:
///         int[,]
///         int[, // keep
///             ,]
///         new int[
///             2,
///             3
///         ]
///         new byte[
///             headerLength + payloadLength
///         ]
/// </code></example>
internal sealed class ArrayRankSpecifierFormatter
    : SyntaxFormatter<ArrayRankSpecifierSyntax>
{
    internal static ArrayRankSpecifierFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ArrayRankSpecifierSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _
                        when
                            left.IsSeparatorOf(node.Sizes)
                            && right.IsIn(node.Sizes)
                        => InlineSeparator.Space,

                    _ when left.Is(node.OpenBracketToken) => InlineSeparator.None,
                    _ when left.IsIn(node.Sizes) => InlineSeparator.None,
                    _ when right.Is(node.CloseBracketToken) => InlineSeparator.None,
                    _ when right.IsSeparatorOf(node.Sizes) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void Join(ArrayRankSpecifierSyntax node, FormatContext context)
    {
        if (!IsOmittedOnly(node))
        {
            context.JoinListCommas(node.Sizes);

            return;
        }

        List<SyntaxToken> tokens = GetOmittedTokens(node);

        for (int index = 1; index < tokens.Count; index++)
        {
            _ = context.JoinWhitespaceOnly(tokens[index - 1], tokens[index], InlineSeparator.None);
        }
    }

    protected override void ReformatLayout(ArrayRankSpecifierSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);

        if (IsOmittedOnly(node))
        {
            List<SyntaxToken> tokens = GetOmittedTokens(node);

            for (int index = 1; index < tokens.Count; index++)
            {
                _ = context.PlaceHeaderBoundary(
                    tokens[index - 1],
                    tokens[index],
                    index == tokens.Count - 1
                        ? indentCount
                        : indentCount + 1,
                    indentCount + 1
                );
            }

            return;
        }

        bool expanded =
            context.IsAuthoredMultiline(
                node.OpenBracketToken,
                node.Sizes.GetWithSeparators(),
                node.CloseBracketToken,
                includeWidth: true
            );

        _ = context.ReformatSeparatedList(
            node.OpenBracketToken,
            node.Sizes.GetWithSeparators(),
            node.CloseBracketToken,
            indentCount,
            expanded
        );

        if (!expanded
            && (
                node.Sizes.Any(size => context.WillBeMultiline(size))
                || ExceedsWidth(node, context)
            )
        )
        {
            _ = context.ReformatSeparatedList(
                node.OpenBracketToken,
                node.Sizes.GetWithSeparators(),
                node.CloseBracketToken,
                indentCount,
                expanded: true
            );
        }
    }

    protected override bool WillBeMultiline(ArrayRankSpecifierSyntax node, FormatContext context, bool includeWidth) =>
        IsOmittedOnly(node)
            ? OmittedStaysMultiline(node, context)
            : context.IsAuthoredMultiline(
                node.OpenBracketToken,
                node.Sizes.GetWithSeparators(),
                node.CloseBracketToken,
                includeWidth
            )
                || node.Sizes
                    .Any(size => context.WillBeMultiline(size, includeWidth))
                || (includeWidth && ExceedsWidth(node, context));

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ArrayRankSpecifierSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() switch
        {
            SyntaxKind.CloseBracketToken => (parent, 0u),

            _
                when
                    child.IsNode
                    || child.IsKind(SyntaxKind.CommaToken)
                => (parent, 1u),

            _ => context.GetDefaultChildBaseline(parent, child)
        };

    private static bool ExceedsWidth(ArrayRankSpecifierSyntax node, FormatContext context) =>
        context.IsMaxLineLengthExceeded(node.OpenBracketToken);

    private static bool OmittedStaysMultiline(ArrayRankSpecifierSyntax node, FormatContext context)
    {
        List<SyntaxToken> tokens = GetOmittedTokens(node);

        for (int index = 1; index < tokens.Count; index++)
        {
            if (context.StaysSeparated(tokens[index - 1], tokens[index]))
            {
                return true;
            }
        }

        return false;
    }

    private static List<SyntaxToken> GetOmittedTokens(ArrayRankSpecifierSyntax node) =>
        [
            node.OpenBracketToken,
            .. node.Sizes.GetSeparators(),
            node.CloseBracketToken
        ];

    private static bool IsOmittedOnly(ArrayRankSpecifierSyntax node) =>
        node.Sizes
            .All(static entry => entry is OmittedArraySizeExpressionSyntax);
}
