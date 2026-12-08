using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Formats accessor-owned attribute, modifier/keyword, body-start and terminator boundaries.
/// Moves an overlong compact block first, then header parts right to left, stopping when their lines fit.
/// The first header token never moves. Arrow clauses retain their authored exterior placement;
/// their own formatter decides expression breaks. Child interiors and the accessor's first-token
/// placement remain with their owners.
/// </summary>
/// <example>At accessor level 2, default indentation and max_line_length = 26:
/// <code>
/// // Before:
/// class C
/// {
///     public int P
///     {
///         get =&gt; 0;
///         protected internal set { }
///     }
/// }
/// // After (block, then keyword; the remaining modifier line fits exactly):
/// class C
/// {
///     public int P
///     {
///         get =&gt; 0;
///         protected internal
///             set
///         { }
///     }
/// }
/// </code></example>
internal sealed class AccessorDeclarationFormatter : SyntaxFormatter<AccessorDeclarationSyntax>
{
    internal static AccessorDeclarationFormatter Instance { get; } = new();

    protected override void ReformatLayout(AccessorDeclarationSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);

        ReformatStructure(node, context, indentCount);

        if (context.ReformatHeaderPartsForWidth(node, () => GetHeaderParts(node), indentCount))
        {
            ReformatStructure(node, context, indentCount);
        }
    }

    protected override bool WillBeMultiline(AccessorDeclarationSyntax node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDefault(node, includeWidth)
        // Attribute placement separates the accessor whether or not width steps count.
        || (
            node.AttributeLists.Count > 0
            && (
                context.IsAttributeLineLengthExceeded(node, node.AttributeLists[0])
                || context.IsSyntaxLineWidthExceeded(
                    node,
                    node.AttributeLists[0].OpenBracketToken,
                    HeaderWidthLayout.PlacementSyntaxWidthLimit
                )
            )
        );

    private static void ReformatStructure(AccessorDeclarationSyntax node, FormatContext context, uint indentCount)
    {
        _ = context.ReformatBoundaries(
            GetHeaderParts(node),
            BoundaryLayout.Structural(indentCount + 1, breakRequired: false)
        );

        if (node.Body is null
            && node.SemicolonToken.RawKind != 0
        )
        {
            _ = context.ReformatBoundaries(
                [
                    node.ExpressionBody?.AsSyntaxNodeOrToken()
                    ?? node.Keyword,
                    node.SemicolonToken
                ],
                BoundaryLayout.Structural(indentCount, breakRequired: false)
            );
        }

        _ = context.ReformatAttributeSequence(node, indentCount);

        if (node.Body is { } body)
        {
            SyntaxToken firstHeader =
                node.Modifiers.Count > 0
                    ? node.Modifiers[0]
                    : node.Keyword;

            bool separate =
                context.SpansLines(firstHeader, node.GetLastToken())
                || context.IsMaxLineLengthExceeded(body.GetFirstToken(), node);

            _ = context.ReformatBoundaries(
                [node.Keyword, body],
                BoundaryLayout.Structural(indentCount, separate)
            );
        }
        else if (node.ExpressionBody is { } expressionBody)
        {
            _ = context.ReformatBoundaries(
                [node.Keyword, expressionBody],
                BoundaryLayout.Structural(indentCount + 1, breakRequired: false)
            );
        }

        _ = context.ReformatAttributeSequence(node, indentCount);
    }

    private static List<SyntaxNodeOrToken> GetHeaderParts(AccessorDeclarationSyntax node) =>
        [.. node.Modifiers, node.Keyword];

    protected override void NormalizeInlineSpacing(AccessorDeclarationSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        AccessorDeclarationSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when left.Is(node.ExpressionBody) => InlineSeparator.None,
            _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
            _ when right.Is(node.Keyword) => InlineSeparator.Space,
            _ when right.Is(node.Body) => InlineSeparator.Space,
            _ when right.Is(node.ExpressionBody) => InlineSeparator.Space,
            _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
            _ when left.IsIn(node.AttributeLists) => InlineSeparator.Space,
            _ => null
        };
}
