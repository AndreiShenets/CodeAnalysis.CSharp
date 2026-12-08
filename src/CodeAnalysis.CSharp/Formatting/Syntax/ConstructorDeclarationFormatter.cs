using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using HeaderPrediction = AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared.HeaderPrediction;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Formats constructor-owned header, initializer-start, body-start, attribute and semicolon boundaries.
/// Applies required placement before exterior attribute width, whole-body or compact arrow-clause movement, initializer movement
/// the identifier fallback and modifiers after the first, right to left. Child interiors remain unchanged
/// and retain their own formatters.
/// </summary>
/// <example>At declaration baseline 1 with default options:
/// <code>
/// // Before:
///     public
/// C() : base() { }
/// // After:
///     public
///         C()
///         : base()
///     { }
/// </code></example>
internal sealed class ConstructorDeclarationFormatter : SyntaxFormatter<ConstructorDeclarationSyntax>
{
    internal static ConstructorDeclarationFormatter Instance { get; } = new();

    protected override void Join(ConstructorDeclarationSyntax node, FormatContext context)
    {
        _ = context.JoinWhitespaceOnly(node.Identifier, node.ParameterList, InlineSeparator.None);
    }

    protected override void ReformatLayout(ConstructorDeclarationSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);

        HeaderPrediction prediction =
            context.PredictHeader(node, GetFirstHeaderToken(node));

        // A break inside the initializer's arguments that their owners will join keeps the initializer inline.
        bool initializerStaysMultiline =
            node.Initializer is { } originalInitializer
            && context.WillBeMultiline(originalInitializer, includeWidth: false);

        ReformatStructure(node, context, indentCount, prediction, initializerStaysMultiline);

        bool bodyChanged =
            ReformatBodyPlacement(node, context, indentCount, prediction, forWidth: true);

        bool initializerChanged = false;

        if (node.Initializer is { } initializer
            && !HasSeparatedInitializer(node, context)
            && context.IsMaxLineLengthExceeded(initializer.GetFirstToken(), node)
        )
        {
            initializerChanged =
                ReformatInitializerPlacement(
                    node,
                    context,
                    indentCount,
                    prediction,
                    initializerStaysMultiline,
                    forWidth: true
                );
        }

        if (bodyChanged || initializerChanged)
        {
            ReformatStructure(node, context, indentCount, prediction, initializerStaysMultiline);
        }

        bool nameChanged =
            ReformatNamePlacement(node, context, indentCount);

        if (nameChanged)
        {
            ReformatStructure(node, context, indentCount, prediction, initializerStaysMultiline);
        }

        _ = ReformatModifiersForWidth(node, context, indentCount, prediction, initializerStaysMultiline);
    }

    private static bool ReformatModifiersForWidth(
        ConstructorDeclarationSyntax node,
        FormatContext context,
        uint indentCount,
        HeaderPrediction prediction,
        bool initializerStaysMultiline
    )
    {
        bool changed = false;

        bool nameSeparated =
            node.Modifiers.Count > 1
            && !context.OnSameLine(node.Modifiers[node.Modifiers.Count - 1], node.Identifier);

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

            ReformatStructure(node, context, indentCount, prediction, initializerStaysMultiline);
            changed = true;
        }

        return changed;
    }

    private static SyntaxToken GetFirstHeaderToken(ConstructorDeclarationSyntax node) =>
        node.Modifiers.Count > 0
            ? node.Modifiers[0]
            : node.Identifier;

    private static SyntaxNode GetLastHeaderPart(ConstructorDeclarationSyntax node) =>
        (SyntaxNode?)node.Initializer
        ?? node.ParameterList;

    private static void ReformatStructure(
        ConstructorDeclarationSyntax node,
        FormatContext context,
        uint indentCount,
        HeaderPrediction prediction,
        bool initializerStaysMultiline
    )
    {
        _ = context.ReformatBoundaries(
            [
                .. node.Modifiers,
                node.Identifier,
                node.ParameterList
            ],
            BoundaryLayout.Structural(indentCount + 1, breakRequired: false)
        );

        _ = ReformatInitializerPlacement(node, context, indentCount, prediction, initializerStaysMultiline);

        _ = ReformatBodyPlacement(node, context, indentCount, prediction);

        if (node.SemicolonToken.RawKind != 0)
        {
            _ = context.ReformatBoundaries(
                [
                    node.ExpressionBody ?? GetLastHeaderPart(node),
                    node.SemicolonToken
                ],
                BoundaryLayout.Structural(indentCount, breakRequired: false)
            );
        }

        _ = context.ReformatAttributeSequence(
            node,
            indentCount,
            node.AttributeLists.Count > 0
                ? prediction.HeaderPartStaysMultiline
                    || context.HasBreakBetweenDirectParts(
                        node,
                        GetFirstHeaderToken(node),
                        node.GetLastToken()
                    )
                : null
        );
    }

    private static bool ReformatInitializerPlacement(
        ConstructorDeclarationSyntax node,
        FormatContext context,
        uint indentCount,
        HeaderPrediction prediction,
        bool initializerStaysMultiline,
        bool forWidth = false
    )
    {
        if (node.Initializer is not { } initializer)
        {
            return false;
        }

        bool required =
            !HasTrailingInitializerColon(node, context)
            && (
                forWidth
                || prediction.SignatureStaysMultiline
                || context.HasBreakBetweenDirectParts(
                    node,
                    GetFirstHeaderToken(node),
                    node.ParameterList.GetLastToken()
                )
                || initializerStaysMultiline
            );

        return context.ReformatBoundaries(
            [
                (SyntaxNodeOrToken)node.ParameterList,
                initializer
            ],
            BoundaryLayout.Structural(indentCount + 1, required)
        );
    }

    private static bool HasTrailingInitializerColon(ConstructorDeclarationSyntax node, FormatContext context) =>
        node.Initializer is { } initializer
        && context.OnSameLine(node.ParameterList, initializer)
        && MembersQueries.HasLineBreak(context.GetTrailingTrivia(initializer.GetFirstToken()));

    private static bool HasSeparatedInitializer(ConstructorDeclarationSyntax node, FormatContext context) =>
        node.Initializer is { } initializer
        && (
            !context.OnSameLine(node.ParameterList, initializer)
            || HasTrailingInitializerColon(node, context)
        );

    private static bool ReformatBodyPlacement(
        ConstructorDeclarationSyntax node,
        FormatContext context,
        uint indentCount,
        HeaderPrediction prediction,
        bool forWidth = false
    )
    {
        SyntaxNode header = GetLastHeaderPart(node);

        if (node.Body is { } body)
        {
            bool required =
                prediction.HeaderPartStaysMultiline
                || context.HasBreakBetweenDirectParts(
                    node,
                    GetFirstHeaderToken(node),
                    body.GetLastToken()
                )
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
                || HasSeparatedInitializer(node, context)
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

    private static bool ReformatNamePlacement(
        ConstructorDeclarationSyntax node,
        FormatContext context,
        uint indentCount
    )
    {
        if (node.Modifiers.Count == 0)
        {
            return false;
        }

        SyntaxToken preceding = node.Modifiers[node.Modifiers.Count - 1];

        uint headerIndentCount =
            context.OnSameLine(GetFirstHeaderToken(node), preceding)
                ? indentCount
                : indentCount + 1;

        if (!context.OnSameLine(preceding, node.Identifier)
            || !context.IsMaxLineLengthExceeded(node.Identifier, node)
            || context.FollowsNarrowLeftPart(node.Identifier)
            || context.FitsAfterParameterChopping(node.ParameterList, node, node.Identifier, headerIndentCount)
        )
        {
            return false;
        }

        return context.ReformatBoundaries(
            [preceding, node.Identifier],
            BoundaryLayout.Structural(indentCount + 1, breakRequired: true)
        );
    }

    protected override void NormalizeInlineSpacing(ConstructorDeclarationSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        ConstructorDeclarationSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when left.Is(node.Identifier) => InlineSeparator.None,
            _ when left.Is(node.ExpressionBody) => InlineSeparator.None,
            _ when left.Is(node.Initializer) => InlineSeparator.Space,
            _ when right.Is(node.ExpressionBody) => InlineSeparator.Space,
            _ when right.Is(node.Initializer) => InlineSeparator.Space,
            _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when right.Is(node.Body) => InlineSeparator.Space,
            _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
            _ when right.Is(node.Identifier) => InlineSeparator.Space,
            _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
            _ => null
        };

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ConstructorDeclarationSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    )
    {
        if (context.GetAttachedChildBaseline(parent, child) is { } attached)
        {
            return attached;
        }

        if (child.Kind()
            is SyntaxKind.BaseConstructorInitializer
            or SyntaxKind.ThisConstructorInitializer
        )
        {
            return context.IsLineLeading(child)
                ? (parent, 1u)
                : (
                    ChildBaselines.GetPrecedingDirectComponent(parent, child),
                    0u
                );
        }

        if (child.IsKind(SyntaxKind.SemicolonToken))
        {
            return (parent, 0);
        }

        if (child.IsKind(SyntaxKind.ArrowExpressionClause)
            && context.IsLineLeading(child)
            && DeclarationLayout.GetSignatureList(parent) is { } signatureList
            && context.HasMultilineSignature(parent)
        )
        {
            return (signatureList, 1);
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
