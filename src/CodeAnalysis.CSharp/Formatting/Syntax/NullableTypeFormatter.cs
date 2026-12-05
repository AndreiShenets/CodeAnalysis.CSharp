using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of nullable type syntax.</summary>
/// <example>At field level 1:
/// <code>
/// // Before:
///     (int, long)
///
///     ? first;
///     int // keep
///     ? second;
/// // After:
///     (int, long)? first;
///     int // keep
///         ? second;
/// // Before and after (unchanged):
///     int ? spaced;
/// </code></example>
internal sealed class NullableTypeFormatter : SyntaxFormatter<NullableTypeSyntax>
{
    internal static NullableTypeFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(NullableTypeSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.ElementType) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void Join(NullableTypeSyntax node, FormatContext context)
    {
        _ = context.JoinWhitespaceOnly(node.ElementType, node.QuestionToken, InlineSeparator.None);
    }

    protected override void ReformatLayout(NullableTypeSyntax node, FormatContext context)
    {
        _ = context.PlaceHeaderBoundary(
            node.ElementType,
            node.QuestionToken,
            context.GetBaseline(node) + 1
        );
    }

    protected override bool WillBeMultiline(NullableTypeSyntax node, FormatContext context, bool includeWidth) =>
        context.StaysSeparated(node.ElementType, node.QuestionToken)
        || context.WillBeMultiline(node.ElementType, includeWidth);
}
