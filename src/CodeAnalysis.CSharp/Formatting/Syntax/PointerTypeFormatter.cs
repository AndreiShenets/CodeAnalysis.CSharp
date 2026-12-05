using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of pointer type syntax.</summary>
/// <example>At field level 1:
/// <code>
/// // Before:
///     void
///     *
///
///     * first;
///     int // keep
///     * second;
/// // After:
///     void** first;
///     int // keep
///         * second;
/// // Before and after (unchanged):
///     int* spaced;
/// </code></example>
internal sealed class PointerTypeFormatter : SyntaxFormatter<PointerTypeSyntax>
{
    internal static PointerTypeFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(PointerTypeSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.ElementType) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void Join(PointerTypeSyntax node, FormatContext context)
    {
        _ = context.JoinWhitespaceOnly(node.ElementType, node.AsteriskToken, InlineSeparator.None);
    }

    protected override void ReformatLayout(PointerTypeSyntax node, FormatContext context)
    {
        _ = context.PlaceHeaderBoundary(
            node.ElementType,
            node.AsteriskToken,
            context.GetBaseline(node) + 1
        );
    }

    protected override bool WillBeMultiline(PointerTypeSyntax node, FormatContext context, bool includeWidth) =>
        context.StaysSeparated(node.ElementType, node.AsteriskToken)
        || context.WillBeMultiline(node.ElementType, includeWidth);
}
