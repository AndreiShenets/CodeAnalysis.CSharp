using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="BracketedArgumentListSyntax"/>.</summary>
/// <example>With default indentation and max_line_length = 34:
/// <code>
/// // Before:
///         return grid[first, second];
/// // After:
///         return grid[
///             first,
///             second
///         ];
/// </code></example>
internal sealed class BracketedArgumentListFormatter : SyntaxFormatter<BracketedArgumentListSyntax>
{
    internal static BracketedArgumentListFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(BracketedArgumentListSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    protected override void Join(BracketedArgumentListSyntax node, FormatContext context) =>
        context.JoinListCommas(node.Arguments);

    protected override void ReformatLayout(BracketedArgumentListSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        bool expanded =
            context.IsAuthoredMultiline(
                node.OpenBracketToken,
                node.Arguments.GetWithSeparators(),
                node.CloseBracketToken
            );

        _ = context.ReformatSeparatedList(
            node.OpenBracketToken,
            node.Arguments.GetWithSeparators(),
            node.CloseBracketToken,
            indent,
            expanded
        );

        if (!expanded
            && node.Arguments.Count > 0
            && WillChop(node, context, includeWidth: true)
        )
        {
            _ = context.ReformatSeparatedList(
                node.OpenBracketToken,
                node.Arguments.GetWithSeparators(),
                node.CloseBracketToken,
                indent,
                expanded: true
            );
        }
    }

    protected override bool WillBeMultiline(
        BracketedArgumentListSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.IsAuthoredMultiline(
            node.OpenBracketToken,
            node.Arguments.GetWithSeparators(),
            node.CloseBracketToken,
            includeWidth
        )
        || WillChop(node, context, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        BracketedArgumentListSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            child.Kind() switch
            {
                SyntaxKind.CloseBracketToken => (parent, 0u),
                SyntaxKind.CommaToken => (parent, 1u),
                _ => context.GetDefaultChildBaseline(parent, child)
            }
        );

    private static bool WillChop(BracketedArgumentListSyntax node, FormatContext context, bool includeWidth) =>
        node.Arguments.Count > 0
        && AccessAndCreationQueries.WillChopArguments(context, node, node.OpenBracketToken, includeWidth);

    private static InlineSeparator? InlineSeparatorFor(
        BracketedArgumentListSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.OpenBracketToken) => InlineSeparator.None,
            _ when left.IsIn(node.Arguments) => InlineSeparator.None,
            _ when left.IsSeparatorOf(node.Arguments) => InlineSeparator.Space,
            _ => null
        };
}
