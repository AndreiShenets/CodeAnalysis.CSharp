using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Formats destructor-owned header, body-start, attribute and semicolon boundaries.
/// Applies required placement before exterior attribute width, whole-body movement and the
/// <c>~Name()</c> fallback below modifiers, then the second modifier. Child interiors remain unchanged and
/// retain their own formatters.
/// </summary>
/// <example>At declaration baseline 1 with default options:
/// <code>
/// // Before:
///     unsafe
/// ~
///     C() { }
/// // After:
///     unsafe
///         ~C()
///     { }
/// </code></example>
internal sealed class DestructorDeclarationFormatter : SyntaxFormatter<DestructorDeclarationSyntax>
{
    internal static DestructorDeclarationFormatter Instance { get; } = new();

    protected override void Join(DestructorDeclarationSyntax node, FormatContext context)
    {
        _ = context.JoinWhitespaceOnly(node.TildeToken, node.Identifier, InlineSeparator.None);
        _ = context.JoinWhitespaceOnly(node.Identifier, node.ParameterList, InlineSeparator.None);
    }

    protected override void ReformatLayout(DestructorDeclarationSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);

        ReformatStructure(node, context, indentCount);

        bool bodyChanged =
            ReformatBodyPlacement(node, context, indentCount, forWidth: true);

        if (bodyChanged)
        {
            ReformatStructure(node, context, indentCount);
        }

        bool nameChanged =
            ReformatNamePlacement(node, context, indentCount);

        if (nameChanged)
        {
            ReformatStructure(node, context, indentCount);
        }

        _ = ReformatModifiersForWidth(node, context, indentCount);
    }

    private static bool ReformatModifiersForWidth(
        DestructorDeclarationSyntax node,
        FormatContext context,
        uint indentCount
    )
    {
        bool changed = false;

        bool nameSeparated =
            node.Modifiers.Count > 1
            && !context.OnSameLine(node.Modifiers[node.Modifiers.Count - 1], node.TildeToken);

        for (int index = node.Modifiers.Count - 1; nameSeparated && index > 0; index--)
        {
            SyntaxToken modifier = node.Modifiers[index];

            if (!context.OnSameLine(node.Modifiers[index - 1], modifier)
                || !context.IsMaxLineLengthExceeded(modifier, node)
                || context.FollowsNarrowLeftPart(modifier)
            )
            {
                continue;
            }

            _ =
                context.ReformatBoundaries(
                    [node.Modifiers[index - 1], modifier],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: true)
                );

            ReformatStructure(node, context, indentCount);
            changed = true;
        }

        return changed;
    }

    private static SyntaxToken GetFirstHeaderToken(DestructorDeclarationSyntax node) =>
        node.Modifiers.Count > 0
            ? node.Modifiers[0]
            : node.TildeToken;

    private static void ReformatStructure(DestructorDeclarationSyntax node, FormatContext context, uint indentCount)
    {
        _ = context.ReformatBoundaries(
            [
                .. node.Modifiers,
                node.TildeToken,
                node.Identifier,
                node.ParameterList
            ],
            BoundaryLayout.Structural(indentCount + 1, breakRequired: false)
        );

        _ = ReformatBodyPlacement(node, context, indentCount);

        if (node.SemicolonToken.RawKind != 0)
        {
            _ = context.ReformatBoundaries(
                [
                    node.ExpressionBody
                    ?? (SyntaxNodeOrToken)node.ParameterList,
                    node.SemicolonToken
                ],
                BoundaryLayout.Structural(indentCount, breakRequired: false)
            );
        }

        _ = context.ReformatAttributeSequence(
            node,
            indentCount,
            node.AttributeLists.Count > 0
                ? context.SpansLines(GetFirstHeaderToken(node), node.GetLastToken())
                : null
        );
    }

    private static bool ReformatBodyPlacement(
        DestructorDeclarationSyntax node,
        FormatContext context,
        uint indentCount,
        bool forWidth = false
    )
    {
        ParameterListSyntax header = node.ParameterList;

        if (node.Body is { } body)
        {
            bool required =
                HasMultilineHeaderOrBody(node, context)
                || (
                    forWidth
                    && context.IsMaxLineLengthExceeded(body.GetFirstToken(), node)
                );

            return context.ReformatBoundaries(
                [(SyntaxNodeOrToken)header, body],
                BoundaryLayout.Structural(indentCount, required)
            );
        }

        if (node.ExpressionBody is { } clause)
        {
            bool leading =
                context.IsLeading(clause)
                || MembersQueries.HasLineBreak(context.GetLeadingTrivia(clause))
                || MembersQueries.HasLineBreak(context.GetTrailingTrivia(header))
                || (
                    forWidth
                    && !context.WillBeMultiline(clause, includeWidth: false)
                    && context.IsMaxLineLengthExceeded(clause.GetFirstToken(), node)
                );

            return context.ReformatBoundaries(
                [(SyntaxNodeOrToken)header, clause],
                BoundaryLayout.Structural(indentCount + 1, leading)
            );
        }

        return false;
    }

    private static bool HasMultilineHeaderOrBody(DestructorDeclarationSyntax node, FormatContext context) =>
        context.SpansLines(GetFirstHeaderToken(node), node.GetLastToken());

    private static bool ReformatNamePlacement(DestructorDeclarationSyntax node, FormatContext context, uint indentCount)
    {
        if (node.Modifiers.Count == 0)
        {
            return false;
        }

        SyntaxToken preceding = node.Modifiers[node.Modifiers.Count - 1];

        if (!context.OnSameLine(preceding, node.TildeToken)
            || !context.IsMaxLineLengthExceeded(node.TildeToken, node)
        )
        {
            return false;
        }

        return context.ReformatBoundaries(
            [preceding, node.TildeToken],
            BoundaryLayout.Structural(indentCount + 1, breakRequired: true)
        );
    }

    protected override void NormalizeInlineSpacing(DestructorDeclarationSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        DestructorDeclarationSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.TildeToken) => InlineSeparator.None,
            _ when left.Is(node.Identifier) => InlineSeparator.None,
            _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when left.Is(node.ExpressionBody) => InlineSeparator.None,
            _ when right.Is(node.Body) => InlineSeparator.Space,
            _ when right.Is(node.ExpressionBody) => InlineSeparator.Space,
            _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
            _ when right.Is(node.TildeToken) => InlineSeparator.Space,
            _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
            _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ => null
        };

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        DestructorDeclarationSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    )
    {
        if (context.GetAttachedChildBaseline(parent, child) is { } attached)
        {
            return attached;
        }

        if (child.IsKind(SyntaxKind.SemicolonToken))
        {
            return (parent, 0);
        }

        if (child.IsKind(SyntaxKind.ArrowExpressionClause))
        {
            return !context.IsLineLeading(child)
                ? (
                    ChildBaselines.GetPrecedingDirectComponent(parent, child),
                    0u
                )
                : context.GetDefaultChildBaseline(parent, child);
        }

        uint offset =
            context.OnSameLine(
                context.GetFirstHeaderToken(parent),
                context.FirstToken(child)
            )
                ? 0u
                : 1u;

        return (parent, offset);
    }
}
