#if ROSLYN_5_12_OR_GREATER
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="WithElementSyntax"/>.</summary>
/// <example>At element baseline 3 with default options:
/// <code>
/// // Before:
///             with
///
///             (capacity: 10)
/// // After:
///             with(capacity: 10)
/// // Before:
///             with // guard
///
///             (capacity: 10)
/// // After (the comment protects the separation):
///             with // guard
///                 (capacity: 10)
/// // Before and after (unchanged):
///             with  (capacity: 10)
/// </code></example>
internal sealed class WithElementFormatter : SyntaxFormatter<WithElementSyntax>
{
    internal static WithElementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(WithElementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    protected override void Join(WithElementSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.WithKeyword, node.ArgumentList, InlineSeparator.None);

    protected override void ReformatLayout(WithElementSyntax node, FormatContext context) =>
        _ = context.ReformatUnaryOperandBoundary(
            node.WithKeyword,
            node.ArgumentList,
            context.GetBaseline(node)
        );

    protected override bool WillBeMultiline(WithElementSyntax node, FormatContext context, bool includeWidth) =>
        context.StaysSeparated(node.WithKeyword, node.ArgumentList)
        || context.WillBeMultiline(node.ArgumentList, includeWidth);

    private static InlineSeparator? InlineSeparatorFor(
        WithElementSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.WithKeyword) => InlineSeparator.None,
            _ => null
        };
}
#endif
