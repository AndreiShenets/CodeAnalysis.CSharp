using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="ArgumentListSyntax"/>.</summary>
/// <example>With default indentation and max_line_length = 27:
/// <code>
/// // Before:
/// System.Console.WriteLine(1);
/// // After:
/// System.Console.WriteLine(
///     1
/// );
/// </code></example>
internal sealed class ArgumentListFormatter : SyntaxFormatter<ArgumentListSyntax>
{
    internal static ArgumentListFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ArgumentListSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    protected override void Join(ArgumentListSyntax node, FormatContext context)
    {
        if (node.Arguments.Count == 0)
        {
            _ = context.JoinWhitespaceOnly(node.OpenParenToken, node.CloseParenToken, InlineSeparator.None);

            return;
        }

        context.JoinListCommas(node.Arguments);
    }

    protected override void ReformatLayout(ArgumentListSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        bool expanded =
            context.IsAuthoredMultiline(
                node.OpenParenToken,
                node.Arguments.GetWithSeparators(),
                node.CloseParenToken
            );

        if (node.Arguments.Count == 0)
        {
            expanded = !context.OnSameLine(node.OpenParenToken, node.CloseParenToken);
        }

        _ = context.ReformatSeparatedList(
            node.OpenParenToken,
            node.Arguments.GetWithSeparators(),
            node.CloseParenToken,
            indent,
            expanded
        );

        if (!expanded
            && node.Arguments.Count > 0
            && WillChop(node, context, includeWidth: true)
        )
        {
            _ = context.ReformatSeparatedList(
                node.OpenParenToken,
                node.Arguments.GetWithSeparators(),
                node.CloseParenToken,
                indent,
                expanded: true
            );
        }
    }

    protected override bool WillBeMultiline(ArgumentListSyntax node, FormatContext context, bool includeWidth) =>
        node.Arguments.Count == 0
            ? context.StaysSeparated(node.OpenParenToken, node.CloseParenToken)
            :
                context.IsAuthoredMultiline(
                    node.OpenParenToken,
                    node.Arguments.GetWithSeparators(),
                    node.CloseParenToken,
                    includeWidth
                )
                || WillChop(node, context, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ArgumentListSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            child.Kind() switch
            {
                SyntaxKind.CloseParenToken => (parent, 0u),
                SyntaxKind.CommaToken => (parent, 1u),
                _ => context.GetDefaultChildBaseline(parent, child)
            }
        );

    private static bool WillChop(ArgumentListSyntax node, FormatContext context, bool includeWidth) =>
        node.Arguments.Count > 0
        && AccessAndCreationQueries.WillChopArguments(context, node, node.OpenParenToken, includeWidth);

    private static InlineSeparator? InlineSeparatorFor(
        ArgumentListSyntax node,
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
