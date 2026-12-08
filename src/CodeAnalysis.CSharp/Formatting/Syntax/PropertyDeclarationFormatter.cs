using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Formats property-owned header, attribute, accessor-list start, arrow/initializer start and terminator
/// boundaries. Applies attribute and rightmost arrow/initializer width reductions first, then moves the name
/// component, the type and finally modifiers from right to left as needed, remeasuring after each step.
/// Header moves are skipped while a compact accessor list still shares the identifier's line, because they
/// would only move the intact list below it. An initializer equals alone on its line first joins the token
/// before it with one space at a whitespace-only boundary.
/// Child interiors remain opaque; their formatters run only through ordinary traversal.
/// </summary>
/// <example>At declaration level 1, with max_line_length = 29 and default indentation:
/// <code>
/// // Before:
/// class C
/// {
///     public static System.Int32 VeryLongPropertyName
///     {
///         get;
///     }
/// }
/// // After:
/// class C
/// {
///     public static
///         System.Int32
///         VeryLongPropertyName
///     {
///         get;
///     }
/// }
/// </code></example>
internal sealed class PropertyDeclarationFormatter : SyntaxFormatter<PropertyDeclarationSyntax>
{
    internal static PropertyDeclarationFormatter Instance { get; } = new();

    protected override void Join(PropertyDeclarationSyntax node, FormatContext context)
    {
        if (node.Initializer is { } initializer)
        {
            _ = MembersQueries.JoinLoneEquals(context, node, initializer);
        }
    }

    protected override void ReformatLayout(PropertyDeclarationSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);

        // Read on the registered node, without a maximum width: a type whose only breaks its owners will join
        // keeps the header together, and width reductions stay with the header's own steps.
        bool typeStaysMultiline =
            context.WillBeMultiline(node.Type, includeWidth: false);

        // A break inside a header part or the accessor list that its owners will join keeps the list inline.
        // Read without a maximum width, like the type: width reductions stay with the header's own steps,
        // which move a later part, such as an initializer, before a part to its left measures its line.
        bool headerPartWillBeMultiline =
            context.HasPartThatWillBeMultiline(
                node,
                GetFirstHeaderToken(node),
                node.AccessorList?.GetLastToken()
                ?? node.Identifier,
                includeWidth: false
            );

        ReformatStructure(
            node,
            context,
            indentCount,
            typeStaysMultiline,
            headerPartWillBeMultiline
        );

        // A compact list's own width expansion belongs to the accessor-list owner; header breaks
        // would only move the intact list below the header.
        if (HasCompactAccessorListOnHeaderLine(node, context))
        {
            return;
        }

        SyntaxToken name = GetNameToken(node);

        if (CanWrap(node, context, name, indentCount))
        {
            _ = ReformatNamePlacement(node, context, indentCount);

            ReformatStructure(
                node,
                context,
                indentCount,
                typeStaysMultiline,
                headerPartWillBeMultiline
            );
        }

        if (node.Modifiers.Count > 0
            && CanWrap(
                node,
                context,
                node.Type.GetFirstToken(),
                indentCount
            )
        )
        {
            _ = ReformatTypePlacement(node, context, indentCount);

            ReformatStructure(
                node,
                context,
                indentCount,
                typeStaysMultiline,
                headerPartWillBeMultiline
            );
        }

        // Modifiers wrap only once the type no longer shares the first header line.
        bool typeSeparated =
            node.Modifiers.Count > 0
            && !context.OnSameLine(
                node.Modifiers[node.Modifiers.Count - 1],
                node.Type.GetFirstToken()
            );

        for (int index = node.Modifiers.Count - 1; typeSeparated && index > 0; index--)
        {
            if (!CanWrap(node, context, node.Modifiers[index], indentCount))
            {
                continue;
            }

            _ =
                ReformatModifierPlacement(node, context, index, indentCount);

            ReformatStructure(
                node,
                context,
                indentCount,
                typeStaysMultiline,
                headerPartWillBeMultiline
            );
        }
    }

    private static void ReformatStructure(
        PropertyDeclarationSyntax node,
        FormatContext context,
        uint indentCount,
        bool typeStaysMultiline,
        bool headerPartWillBeMultiline
    )
    {
        _ = ReformatHeader(node, context, indentCount, typeStaysMultiline);

        _ = ReformatSemicolonBoundary(node, context, indentCount);

        _ = context.ReformatAttributeSequence(node, indentCount);

        // Width order: a compact initializer moves first, then a compact accessor list that still overflows
        // moves below the header for its own expansion, before any header wrapping.

        if (node.Initializer is { } initializer)
        {
            _ = ReformatClausePlacement(
                context,
                initializer,
                indentCount,
                IsCompactClauseOverWidth(node, context, initializer)
            );
        }

        if (node.AccessorList is { } accessorList)
        {
            _ = ReformatAccessorListPlacement(
                node,
                context,
                accessorList,
                indentCount,
                headerPartWillBeMultiline
                || context.HasBreakBetweenDirectParts(
                    node,
                    GetFirstHeaderToken(node),
                    accessorList.GetLastToken()
                )
                || AccessorListFormatter.WillExpandForWidth(accessorList, context, node)
            );
        }
        else if (node.ExpressionBody is { } expressionBody)
        {
            _ = ReformatClausePlacement(
                context,
                expressionBody,
                indentCount,
                IsArrowClauseOverWidth(node, context, expressionBody)
            );
        }

        _ = context.ReformatAttributeSequence(node, indentCount);
    }

    private static SyntaxToken GetFirstHeaderToken(PropertyDeclarationSyntax node) =>
        node.Modifiers.Count > 0
            ? node.Modifiers[0]
            : node.Type.GetFirstToken();

    private static SyntaxToken GetNameToken(PropertyDeclarationSyntax node) =>
        node.ExplicitInterfaceSpecifier?.GetFirstToken()
        ?? node.Identifier;

    private static bool HasCompactAccessorListOnHeaderLine(PropertyDeclarationSyntax node, FormatContext context) =>
        node.AccessorList is { } accessorList
        && !context.WillBeMultiline(accessorList, includeWidth: false)
        && context.OnSameLine(node.Identifier, accessorList.OpenBraceToken);

    private static bool IsArrowClauseOverWidth(
        PropertyDeclarationSyntax node,
        FormatContext context,
        ArrowExpressionClauseSyntax clause
    ) =>
        context.OnSameLine(
            clause.ArrowToken,
            clause.Expression.GetFirstToken()
        )
        && context.IsMaxLineLengthExceeded(clause.ArrowToken, node);

    private static bool IsCompactClauseOverWidth(
        PropertyDeclarationSyntax node,
        FormatContext context,
        SyntaxNode clause
    ) =>
        !context.WillBeMultiline(clause, includeWidth: false)
        && context.IsMaxLineLengthExceeded(clause.GetFirstToken(), node);

    private static bool CanWrap(
        PropertyDeclarationSyntax node,
        FormatContext context,
        SyntaxToken first,
        uint indentCount
    )
    {
        if (!context.OnSameLine(first.GetPreviousToken(), first)
            || !context.IsMaxLineLengthExceeded(first, node)
            || context.FollowsNarrowLeftPart(first)
        )
        {
            return false;
        }

        uint lineIndentCount =
            indentCount
            + (
                context.OnSameLine(GetFirstHeaderToken(node), first)
                    ? 0u
                    : 1u
            );

        return context.IsMaxLineLengthExceeded(first, node, lineIndentCount);
    }

    private static bool ReformatHeader(
        PropertyDeclarationSyntax node,
        FormatContext context,
        uint indentCount,
        bool typeStaysMultiline
    )
    {
        bool headerStartChanged = false;
        SyntaxToken firstHeader = GetFirstHeaderToken(node);

        if (node.AttributeLists.Count > 0
            && context.IsLeading(firstHeader)
        )
        {
            // Declaration-leading trivia belongs to the attributes. Correct a separately
            // placed header token without altering attribute placement or exterior gaps.
            bool leadingChanged =
                context.ReformatLeadingTrivia(firstHeader, indentCount);

            headerStartChanged |= leadingChanged;
        }

        List<SyntaxNodeOrToken> components =
            [
                .. node.Modifiers,
                node.Type,
                node.ExplicitInterfaceSpecifier?.AsSyntaxNodeOrToken()
                ?? node.Identifier
            ];

        bool changed =
            context.ReformatBoundaries(
                components,
                BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: false)
            );

        if (node.Type is not RefTypeSyntax
            && typeStaysMultiline
        )
        {
            List<SyntaxNodeOrToken> typeComponents = [];

            if (node.Modifiers.Count > 0)
            {
                typeComponents.Add(node.Modifiers.Last());
            }

            typeComponents.Add(node.Type);

            typeComponents.Add(
                node.ExplicitInterfaceSpecifier?.AsSyntaxNodeOrToken()
                ?? node.Identifier
            );

            bool typeChanged =
                context.ReformatBoundaries(
                    typeComponents,
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: true)
                );

            changed |= typeChanged;
        }

        if (node.ExplicitInterfaceSpecifier is null)
        {
            return changed || headerStartChanged;
        }

        // The specifier's starting line is the property line or an ordinary continuation line.
        uint specifierIndentCount =
            indentCount
            + (
                context.OnSameLine(
                    GetFirstHeaderToken(node),
                    node.ExplicitInterfaceSpecifier.GetFirstToken()
                )
                    ? 0u
                    : 1u
            );

        bool identifierChanged =
            context.ReformatBoundaries(
                [node.ExplicitInterfaceSpecifier, node.Identifier],
                BoundaryLayout.Structural(indentCount: specifierIndentCount + 1, breakRequired: false)
            );

        return changed || headerStartChanged || identifierChanged;
    }

    private static bool ReformatNamePlacement(
        PropertyDeclarationSyntax node,
        FormatContext context,
        uint indentCount
    ) =>
        context.ReformatBoundaries(
            [
                node.Type,
                node.ExplicitInterfaceSpecifier?.AsSyntaxNodeOrToken()
                ?? node.Identifier
            ],
            BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: true)
        );

    private static bool ReformatTypePlacement(
        PropertyDeclarationSyntax node,
        FormatContext context,
        uint indentCount
    ) =>
        context.ReformatBoundaries(
            [node.Modifiers.Last(), node.Type],
            BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: true)
        );

    private static bool ReformatModifierPlacement(
        PropertyDeclarationSyntax node,
        FormatContext context,
        int index,
        uint indentCount
    ) =>
        context.ReformatBoundaries(
            [node.Modifiers[index - 1], node.Modifiers[index]],
            BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: true)
        );

    private static bool ReformatAccessorListPlacement(
        PropertyDeclarationSyntax node,
        FormatContext context,
        AccessorListSyntax accessorList,
        uint indentCount,
        bool newLineRequired
    ) =>
        context.ReformatBoundaries(
            [node.Identifier, accessorList],
            BoundaryLayout.Structural(indentCount, newLineRequired)
        );

    private static bool ReformatClausePlacement(
        FormatContext context,
        SyntaxNode clause,
        uint indentCount,
        bool newLineRequired
    ) =>
        context.ReformatBoundaries(
            [
                clause.GetFirstToken().GetPreviousToken(),
                clause
            ],
            BoundaryLayout.Structural(indentCount + 1, newLineRequired)
        );

    private static bool ReformatSemicolonBoundary(
        PropertyDeclarationSyntax node,
        FormatContext context,
        uint indentCount
    ) =>
        (
            node.Initializer as SyntaxNode
            ?? node.ExpressionBody
        ) is { } preceding
        && !node.SemicolonToken.IsMissing
        && context.ReformatBoundary(
            preceding.GetLastToken(),
            node.SemicolonToken,
            BoundaryLayout.Structural(indentCount, breakRequired: false)
        );

    protected override void NormalizeInlineSpacing(PropertyDeclarationSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        PropertyDeclarationSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Type) => InlineSeparator.Space,
            _ when left.Is(node.Identifier) => InlineSeparator.Space,
            _ when left.Is(node.ExpressionBody) => InlineSeparator.None,
            _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when left.Is(node.AccessorList) => InlineSeparator.Space,
            _ when left.Is(node.Initializer) => InlineSeparator.None,

            _ when left.Is(node.ExplicitInterfaceSpecifier)
                => InlineSeparator.None,

            _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when right.Is(node.Type) => InlineSeparator.Space,
            _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
            _ => null
        };

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        PropertyDeclarationSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    )
    {
        if (
            child.Kind()
                is SyntaxKind.IdentifierToken
                or SyntaxKind.ThisKeyword
                or SyntaxKind.OperatorKeyword
            && ChildBaselines.GetPrecedingDirectComponent(parent, child)
                .AsNode()
                is ExplicitInterfaceSpecifierSyntax specifier
        )
        {
            return context.IsLineLeading(child)
                ? (specifier, 1u)
                : (specifier.DotToken, 0u);
        }

        return context.GetDefaultChildBaseline(parent, child);
    }
}
