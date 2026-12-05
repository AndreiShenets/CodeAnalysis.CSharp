using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="NameEqualsSyntax"/>.</summary>
/// <example>At name baseline 0 with default options:
/// <code>
/// // Before:
/// using Text
///         =
///     System.String;
/// // After:
/// using Text =
///     System.String;
/// // Before (an authored leading equals keeps its target):
/// using Text
///
///         = System.String;
/// // After:
/// using Text
///     = System.String;
/// // Before and after (unchanged: inline spacing is preserved):
/// using Text  =  System.String;
/// </code></example>
internal sealed class NameEqualsFormatter : SyntaxFormatter<NameEqualsSyntax>
{
    internal static NameEqualsFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(NameEqualsSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    protected override void Join(NameEqualsSyntax node, FormatContext context)
    {
        if (AccessAndCreationQueries.CanJoinLoneEquals(context, node.EqualsToken))
        {
            _ = context.JoinWhitespaceOnly(node.Name, node.EqualsToken, InlineSeparator.Space);
        }
    }

    protected override void ReformatLayout(NameEqualsSyntax node, FormatContext context) =>
        _ = context.ReformatBoundary(
            node.Name,
            node.EqualsToken,
            BoundaryLayout.Structural(context.GetBaseline(node) + 1, breakRequired: false)
        );

    protected override bool WillBeMultiline(NameEqualsSyntax node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDefault(node, includeWidth)
        && !AccessAndCreationQueries.CanJoinLoneEquals(context, node.EqualsToken);

    private static InlineSeparator? InlineSeparatorFor(
        NameEqualsSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Name) => InlineSeparator.Space,
            _ => null
        };
}
