using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="AnonymousObjectMemberDeclaratorSyntax"/>.</summary>
/// <example>At member baseline 3 and max_line_length = 45:
/// <code>
/// // Before:
///             Name = "A deliberately long value"
/// // After:
///             Name =
///                 "A deliberately long value"
/// // Before:
///             Value // keep
///                 =
///
///       1
/// // After:
///             Value // keep
///                 = 1
/// // Before and after (unchanged: "Id =" is a narrow left part):
///             Id = "A deliberately long value"
/// // Before and after (unchanged: the authored leading equals keeps its expression):
///             Name
///                 = "A deliberately long value"
/// </code></example>
internal sealed class AnonymousObjectMemberDeclaratorFormatter
    : SyntaxFormatter<AnonymousObjectMemberDeclaratorSyntax>
{
    internal static AnonymousObjectMemberDeclaratorFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(AnonymousObjectMemberDeclaratorSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    /// <summary>Joins the value to an <c>=</c> that protective trivia keeps apart from its name.</summary>
    protected override void Join(AnonymousObjectMemberDeclaratorSyntax node, FormatContext context)
    {
        if (node.NameEquals is { } name
            && context.StaysSeparated(name.Name, name.EqualsToken)
        )
        {
            _ = context.JoinWhitespaceOnly(name, node.Expression, InlineSeparator.Space);
        }
    }

    protected override void ReformatLayout(AnonymousObjectMemberDeclaratorSyntax node, FormatContext context)
    {
        if (node.NameEquals is not { } name)
        {
            return;
        }

        uint indent = context.GetBaseline(node);

        if (context.WillBeMultiline(name, includeWidth: false))
        {
            _ = context.ReformatBoundary(
                name,
                node.Expression,
                BoundaryLayout.Structural(indent + 2, breakRequired: false)
            );

            return;
        }

        bool breakRequired = WillBreakAfterEquals(node, context, includeWidth: true);

        _ = context.ReformatBoundary(
            name,
            node.Expression,
            BoundaryLayout.Structural(indent + 1, breakRequired)
        );
    }

    protected override bool WillBeMultiline(
        AnonymousObjectMemberDeclaratorSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.IsMultilineByDirectParts(node, includeWidth)
        || context.WillBeMultiline(node.Expression, includeWidth)
        || WillBreakAfterEquals(node, context, includeWidth);

    private static bool WillBreakAfterEquals(
        AnonymousObjectMemberDeclaratorSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        node.NameEquals is { } name
        && !context.WillBeMultiline(name, includeWidth)
        && context.OnSameLine(name, node.Expression)
        && (
            context.WillBeMultiline(node.Expression, includeWidth)
            || (
                includeWidth
                && context.GetTrailingTrivia(name.EqualsToken)
                    .All(static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia))
                && !context.FollowsNarrowLeftPart(node.Expression.GetFirstToken())
                && context.IsMaxLineLengthExceeded(name.EqualsToken)
            )
        );

    private static InlineSeparator? InlineSeparatorFor(
        AnonymousObjectMemberDeclaratorSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.NameEquals) => InlineSeparator.Space,
            _ => null
        };
}
