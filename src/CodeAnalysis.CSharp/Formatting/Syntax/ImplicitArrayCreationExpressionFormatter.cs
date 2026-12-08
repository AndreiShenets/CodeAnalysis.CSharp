using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="ImplicitArrayCreationExpressionSyntax"/>.</summary>
/// <example>At baseline 2:
/// <code>
/// // Before:
///         new
///             [] { 1 }
///         new[, // keep
///         ,] { { { 1 } } }
///         new[ // keep
///             ] { 1 }
/// // After:
///         new[] { 1 }
///         new[, // keep
///             ,] { { { 1 } } }
///         new[ // keep
///         ] { 1 }
/// // Before and after (unchanged):
///         new[] { 1, 2 }
/// </code></example>
internal sealed class ImplicitArrayCreationExpressionFormatter
    : SyntaxFormatter<ImplicitArrayCreationExpressionSyntax>
{
    internal static ImplicitArrayCreationExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ImplicitArrayCreationExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    protected override void Join(ImplicitArrayCreationExpressionSyntax node, FormatContext context)
    {
        _ = context.JoinWhitespaceOnly(node.NewKeyword, node.OpenBracketToken, InlineSeparator.None);

        SyntaxToken previous = node.OpenBracketToken;

        foreach (SyntaxToken comma in node.Commas)
        {
            _ = context.JoinWhitespaceOnly(previous, comma, InlineSeparator.None);
            previous = comma;
        }

        _ = context.JoinWhitespaceOnly(previous, node.CloseBracketToken, InlineSeparator.None);
    }

    protected override void ReformatLayout(ImplicitArrayCreationExpressionSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        bool initializerMultiline =
            context.WillBeMultiline(node.Initializer)
            || context.HasHeaderPartThatWillBeMultiline(node, node.Initializer);

        _ = context.PlaceHeaderBoundary(node.NewKeyword, node.OpenBracketToken, indent + 1);

        SyntaxToken previous = node.OpenBracketToken;

        foreach (SyntaxToken comma in node.Commas)
        {
            _ = context.PlaceHeaderBoundary(previous, comma, indent + 1);
            previous = comma;
        }

        _ = context.PlaceHeaderBoundary(
            previous,
            node.CloseBracketToken,
            indent,
            commentIndentCount: indent + 1
        );

        _ = context.ReformatInitializerPlacement(node, node.Initializer, indent, initializerMultiline);
    }

    protected override bool WillBeMultiline(
        ImplicitArrayCreationExpressionSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.IsMultilineByDirectParts(node, includeWidth)
        || context.WillBeMultiline(node.Initializer, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ImplicitArrayCreationExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            child switch
            {
                _ when child.AsNode() is InitializerExpressionSyntax => (parent, 0u),
                _ when child.Is(parent.CloseBracketToken) => (parent, 0u),
                _ => context.GetDefaultChildBaseline(parent, child)
            }
        );

    private static InlineSeparator? InlineSeparatorFor(
        ImplicitArrayCreationExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.NewKeyword) => InlineSeparator.None,
            _ when left.Is(node.OpenBracketToken) => InlineSeparator.None,
            _ when left.Is(node.CloseBracketToken) => InlineSeparator.Space,
            _ when left.IsIn(node.Commas) => InlineSeparator.None,
            _ => null
        };
}
