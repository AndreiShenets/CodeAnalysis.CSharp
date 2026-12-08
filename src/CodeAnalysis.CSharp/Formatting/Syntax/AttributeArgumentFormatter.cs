using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the boundary after an attribute argument's name. After <c>name:</c>, authored breaks stay with the.</summary>
/// <example>At argument baseline 3 with default options:
/// <code>
/// // Before:
///             message:
///                     "x"
/// // After (Changed = true):
///             message:
///                 "x"
/// // Before:
///             DiagnosticId =
///                     "A"
/// // After (Changed = true):
///             DiagnosticId =
///                 "A"
/// </code></example>
internal sealed class AttributeArgumentFormatter : SyntaxFormatter<AttributeArgumentSyntax>
{
    internal static AttributeArgumentFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(AttributeArgumentSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        AttributeArgumentSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.NameEquals) => InlineSeparator.Space,
            _ when left.Is(node.NameColon) => InlineSeparator.Space,
            _ => null
        };

    /// <summary>Joins the value to an <c>=</c> that protective trivia keeps apart from its name.</summary>
    protected override void Join(AttributeArgumentSyntax node, FormatContext context)
    {
        if (node.NameEquals is { } equals
            && context.StaysSeparated(equals.Name, equals.EqualsToken)
        )
        {
            _ = context.JoinWhitespaceOnly(equals, node.Expression, InlineSeparator.Space);
        }
    }

    protected override void ReformatLayout(AttributeArgumentSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        if (node.NameColon is { } colon)
        {
            _ = context.ReformatBoundary(
                colon,
                node.Expression,
                BoundaryLayout.Structural(
                    indent + 1,
                    context.WillBeMultiline(node.Expression)
                )
            );
        }
        else if (node.NameEquals is { } equals)
        {
            if (context.WillBeMultiline(equals, includeWidth: false))
            {
                _ = context.ReformatBoundary(
                    equals,
                    node.Expression,
                    BoundaryLayout.Structural(indent + 2, false)
                );
            }
            else
            {
                _ = context.ReformatBoundary(
                    equals,
                    node.Expression,
                    BoundaryLayout.Structural(
                        indent + 1,
                        WillBreakAfterEquals(node, context, includeWidth: true)
                    )
                );
            }
        }
    }

    protected override bool WillBeMultiline(AttributeArgumentSyntax node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDirectParts(node, includeWidth)
        || context.WillBeMultiline(node.Expression, includeWidth)
        || WillBreakAfterEquals(node, context, includeWidth);

    private static bool WillBreakAfterEquals(AttributeArgumentSyntax node, FormatContext context, bool includeWidth)
    {
        if (node.NameEquals is not { } equals
            || context.WillBeMultiline(equals, includeWidth: false)
            || !context.OnSameLine(
                equals.EqualsToken,
                node.Expression.GetFirstToken()
            )
        )
        {
            return false;
        }

        return context.WillBeMultiline(node.Expression, includeWidth)
            || (
                includeWidth
                && context.GetTrailingTrivia(equals.EqualsToken)
                    .All(static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia))
                && !context.FollowsNarrowLeftPart(node.Expression.GetFirstToken())
                && context.IsMaxLineLengthExceeded(equals.EqualsToken)
            );
    }
}
