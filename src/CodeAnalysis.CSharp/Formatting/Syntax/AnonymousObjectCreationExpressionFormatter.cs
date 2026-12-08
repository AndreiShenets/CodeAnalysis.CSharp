using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="AnonymousObjectCreationExpressionSyntax"/>.</summary>
/// <example>At baseline 2:
/// <code>
/// // Before:
///         new {
///             First = 1
///             , Second = 2
///         }
/// // After:
///         new
///         {
///             First = 1,
///             Second = 2
///         }
/// // Before and after (unchanged):
///         new { First = 1, Second = 2 }
/// </code></example>
internal sealed class AnonymousObjectCreationExpressionFormatter
    : SyntaxFormatter<AnonymousObjectCreationExpressionSyntax>
{
    internal static AnonymousObjectCreationExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(
        AnonymousObjectCreationExpressionSyntax node,
        FormatContext context
    ) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    protected override void Join(AnonymousObjectCreationExpressionSyntax node, FormatContext context) =>
        context.JoinListCommas(node.Initializers);

    protected override void ReformatLayout(AnonymousObjectCreationExpressionSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        bool expanded = WillBeMultiline(node, context, includeWidth: true);

        if (expanded)
        {
            _ = context.ReformatBoundary(
                node.NewKeyword,
                node.OpenBraceToken,
                BoundaryLayout.Structural(indent, breakRequired: true)
            );
        }

        _ = context.ReformatSeparatedList(
            node.OpenBraceToken,
            node.Initializers.GetWithSeparators(),
            node.CloseBraceToken,
            indent,
            expanded
        );
    }

    protected override bool WillBeMultiline(
        AnonymousObjectCreationExpressionSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.IsAuthoredMultiline(
            node.OpenBraceToken,
            node.Initializers.GetWithSeparators(),
            node.CloseBraceToken,
            includeWidth
        )
        || (
            node.Initializers.Count > 0
            && (
                node.Initializers.Count > 3
                || context.IsSyntaxWidthExceeded(node.NewKeyword, node.CloseBraceToken, 50)
                || !context.OnSameLine(node.NewKeyword, node.OpenBraceToken)
                || (
                    includeWidth
                    && context.IsMaxLineLengthExceeded(node.NewKeyword)
                )
            )
        );

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        AnonymousObjectCreationExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            child.Kind() switch
            {
                SyntaxKind.OpenBraceToken
                or SyntaxKind.CloseBraceToken
                    => (parent, 0u),

                _ => context.GetDefaultChildBaseline(parent, child)
            }
        );

    private static InlineSeparator? InlineSeparatorFor(
        AnonymousObjectCreationExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.NewKeyword) => InlineSeparator.Space,
            _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
            _ when left.IsSeparatorOf(node.Initializers) => InlineSeparator.Space,
            _ when right.Is(node.CloseBraceToken) => InlineSeparator.Space,
            _ when right.IsSeparatorOf(node.Initializers) => InlineSeparator.None,
            _ => null
        };
}
