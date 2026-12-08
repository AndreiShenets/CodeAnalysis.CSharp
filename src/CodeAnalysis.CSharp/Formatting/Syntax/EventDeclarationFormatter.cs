using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Formats event-owned attribute, header and accessor-list start boundaries, then applies header width
/// reductions from right to left: the name component, the type, the event keyword and finally modifiers,
/// one part per step while that part's line is still overlong. The first header part never moves.
/// Header moves are skipped while a compact accessor list still shares the identifier's line, because
/// they would only move the intact list below it. Child interiors, including the accessor list, remain
/// with their own formatters through ordinary traversal.
/// </summary>
/// <example>At declaration level 1 with max_line_length = 18 (<c>private static</c> fits exactly):
/// <code>
/// // Before:
/// class C
/// {
///     private static event D VeryLongEventName
///     {
///         add { }
///         remove { }
///     }
/// }
/// // After:
/// class C
/// {
///     private static
///         event
///         D
///         VeryLongEventName
///     {
///         add { }
///         remove { }
///     }
/// }
/// </code></example>
internal sealed class EventDeclarationFormatter : SyntaxFormatter<EventDeclarationSyntax>
{
    internal static EventDeclarationFormatter Instance { get; } = new();

    protected override void ReformatLayout(EventDeclarationSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);

        // Read without a maximum width, like the type: width reductions stay with the header's own steps,
        // which move a later part, such as an initializer, before a part to its left measures its line.
        bool headerPartWillBeMultiline =
            context.HasPartThatWillBeMultiline(
                node,
                GetFirstHeaderToken(node),
                node.GetLastToken(),
                includeWidth: false
            );

        ReformatStructure(node, context, indentCount, headerPartWillBeMultiline);

        // A compact list's own width expansion belongs to the accessor-list owner; header breaks
        // would only move the intact list below the header.
        if (HasCompactAccessorListOnHeaderLine(node, context))
        {
            return;
        }

        if (CanWrap(node, context, GetNameToken(node), indentCount))
        {
            _ = ReformatBreakBefore(
                context,
                node.Type,
                GetNameComponent(node),
                indentCount
            );

            ReformatStructure(node, context, indentCount, headerPartWillBeMultiline);
        }

        if (
            CanWrap(
                node,
                context,
                node.Type.GetFirstToken(),
                indentCount
            )
        )
        {
            _ = ReformatBreakBefore(context, node.EventKeyword, node.Type, indentCount);

            ReformatStructure(node, context, indentCount, headerPartWillBeMultiline);
        }

        bool prefixChanged =
            context.ReformatHeaderPrefixForWidth(
                node,
                [.. node.Modifiers, node.EventKeyword],
                node.Type.GetFirstToken(),
                indentCount + 1
            );

        if (prefixChanged)
        {
            ReformatStructure(node, context, indentCount, headerPartWillBeMultiline);
        }
    }

    private static void ReformatStructure(
        EventDeclarationSyntax node,
        FormatContext context,
        uint indentCount,
        bool headerPartWillBeMultiline
    )
    {
        _ = ReformatHeader(node, context, indentCount);

        _ = context.ReformatAttributeSequence(node, indentCount);

        if (node.AccessorList is { } accessorList)
        {
            _ = context.ReformatBoundaries(
                [node.Identifier, accessorList],
                BoundaryLayout.Structural(
                    indentCount,
                    headerPartWillBeMultiline
                    || context.HasBreakBetweenDirectParts(
                        node,
                        GetFirstHeaderToken(node),
                        accessorList.GetLastToken()
                    )
                )
            );
        }

        _ = context.ReformatAttributeSequence(node, indentCount);
    }

    private static SyntaxToken GetFirstHeaderToken(EventDeclarationSyntax node) =>
        node.Modifiers.Count > 0
            ? node.Modifiers[0]
            : node.EventKeyword;

    private static SyntaxNodeOrToken GetNameComponent(EventDeclarationSyntax node) =>
        node.ExplicitInterfaceSpecifier?.AsSyntaxNodeOrToken()
        ?? node.Identifier;

    private static SyntaxToken GetNameToken(EventDeclarationSyntax node) =>
        node.ExplicitInterfaceSpecifier?.GetFirstToken()
        ?? node.Identifier;

    private static bool HasCompactAccessorListOnHeaderLine(EventDeclarationSyntax node, FormatContext context) =>
        node.AccessorList is { } accessorList
        && !context.WillBeMultiline(accessorList, includeWidth: false)
        && context.OnSameLine(node.Identifier, accessorList.OpenBraceToken);

    private static bool CanWrap(EventDeclarationSyntax node, FormatContext context, SyntaxToken first, uint indentCount)
    {
        if (!context.OnSameLine(first.GetPreviousToken(), first)
            || context.FollowsNarrowLeftPart(first)
        )
        {
            return false;
        }

        if (!context.IsMaxLineLengthExceeded(first, node))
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

    private static bool ReformatHeader(EventDeclarationSyntax node, FormatContext context, uint indentCount)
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

        List<SyntaxNodeOrToken> parts =
            [
                .. node.Modifiers,
                node.EventKeyword,
                node.Type,
                GetNameComponent(node)
            ];

        bool changed =
            context.ReformatBoundaries(
                parts,
                BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: false)
            );

        if (node.ExplicitInterfaceSpecifier is null)
        {
            return changed || headerStartChanged;
        }

        // The specifier's starting line is the event line or an ordinary continuation line.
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

    private static bool ReformatBreakBefore(
        FormatContext context,
        SyntaxNodeOrToken previous,
        SyntaxNodeOrToken next,
        uint indentCount
    ) =>
        context.ReformatBoundaries(
            [previous, next],
            BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: true)
        );

    protected override void NormalizeInlineSpacing(EventDeclarationSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        EventDeclarationSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when left.Is(node.EventKeyword) => InlineSeparator.Space,
            _ when left.Is(node.Type) => InlineSeparator.Space,
            _ when left.Is(node.Identifier) => InlineSeparator.Space,

            _ when left.Is(node.ExplicitInterfaceSpecifier)
                => InlineSeparator.None,

            _ when right.Is(node.EventKeyword) => InlineSeparator.Space,
            _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
            _ => null
        };

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        EventDeclarationSyntax parent,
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
