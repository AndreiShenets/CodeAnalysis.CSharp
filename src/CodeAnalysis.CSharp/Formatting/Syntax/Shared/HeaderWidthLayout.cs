using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using System;
using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;

/// <summary>
/// Width reduction for declaration headers and entries: parts move to their own continuation lines from the right
/// until the line fits, never after a narrow left part.
/// </summary>
internal static class HeaderWidthLayout
{
    /// <summary>The code width beyond which a type declaration's attribute, base or constraint section moves.</summary>
    internal const uint PlacementSyntaxWidthLimit = 50;

    /// <summary>
    /// Moves header prefix tokens (modifiers and keywords) after the first to a continuation line, right to left,
    /// while the prefix line exceeds the maximum and the token does not share the name's line.
    /// </summary>
    internal static bool ReformatHeaderPrefixForWidth(
        this FormatContext context,
        SyntaxNode node,
        IReadOnlyList<SyntaxToken> prefix,
        SyntaxToken name,
        uint continuationIndentCount
    )
    {
        bool changed = false;

        for (int index = prefix.Count - 1; index > 0; index--)
        {
            SyntaxToken previous = prefix[index - 1];
            SyntaxToken part = prefix[index];

            if (!context.OnSameLine(previous, part)
                || context.OnSameLine(part, name)
                || !context.IsMaxLineLengthExceeded(part, node)
                || context.FollowsNarrowLeftPart(part)
            )
            {
                continue;
            }

            _ =
                context.ReformatBoundary(
                    previous,
                    part,
                    BoundaryLayout.Structural(continuationIndentCount, breakRequired: true)
                );

            changed = true;
        }

        return changed;
    }

    /// <summary>
    /// Moves header parts after the first to their own lines one level beyond <paramref name="indentCount"/>,
    /// right to left, while each part's line exceeds the maximum. Parts are re-read after each move through
    /// <paramref name="getParts"/>.
    /// </summary>
    internal static bool ReformatHeaderPartsForWidth(
        this FormatContext context,
        SyntaxNode node,
        Func<IReadOnlyList<SyntaxNodeOrToken>> getParts,
        uint indentCount,
        SyntaxNode? joiningPart = null
    )
    {
        bool changed = false;

        for (int index = getParts().Count - 1; index > 0; index--)
        {
            IReadOnlyList<SyntaxNodeOrToken> parts = getParts();
            SyntaxToken first = FormatContext.FirstToken(parts[index]);

            // A multiline part moves even after a narrow left part, so its continuation lines align with its start.
            bool multiline =
                parts[index].AsNode() is { } partNode
                && partNode != joiningPart
                && context.IsMultiline(partNode);

            if (!context.CanWrapHeaderPart(node, first, FormatContext.FirstToken(parts[0]), joiningPart, indentCount)
                || (!multiline && context.FollowsNarrowLeftPart(first))
            )
            {
                continue;
            }

            _ =
                context.ReformatBoundary(
                    parts[index - 1],
                    parts[index],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: true)
                );

            changed = true;
        }

        return changed;
    }

    /// <summary>
    /// Returns the level of a list whose opener moved: the registered level when the header still starts the
    /// opener's line, otherwise at least one level beyond the header.
    /// </summary>
    internal static uint GetMovedListIndentCount(
        this FormatContext context,
        SyntaxToken firstHeaderToken,
        SyntaxToken opener,
        uint indentCount,
        uint registeredIndentCount
    ) =>
        context.OnSameLine(firstHeaderToken, opener)
            ? registeredIndentCount
            : Math.Max(registeredIndentCount, indentCount + 1);

    /// <summary>
    /// Moves entry parts after the first to continuation lines at <paramref name="continuationIndentCount"/>, right
    /// to left, while each part's full line, joined with <paramref name="joiningPart"/> when given, exceeds the
    /// maximum.
    /// </summary>
    internal static bool ReformatEntryPartsForWidth(
        this FormatContext context,
        IReadOnlyList<SyntaxNodeOrToken> parts,
        uint continuationIndentCount,
        SyntaxNode? joiningPart = null
    )
    {
        bool changed = false;

        for (int index = parts.Count - 1; index > 0; index--)
        {
            SyntaxToken first = FormatContext.FirstToken(parts[index]);

            (SyntaxToken First, SyntaxToken Last)? joinedRange =
                joiningPart is not null
                    ? context.GetJoinedPartLineRange(first, joiningPart)
                    : null;

            bool exceeded =
                joinedRange is { } range
                    ? context.IsJoinedMaxLineLengthExceeded(range.First, range.Last)
                    : context.IsMaxLineLengthExceeded(first);

            if (!context.OnSameLine(context.PreviousToken(first), first)
                || !exceeded
                || context.FollowsNarrowLeftPart(first)
            )
            {
                continue;
            }

            _ =
                context.ReformatBoundary(
                    parts[index - 1],
                    parts[index],
                    BoundaryLayout.Structural(continuationIndentCount, breakRequired: true)
                );

            changed = true;
        }

        return changed;
    }

    /// <summary>
    /// Tests whether a type declaration's section starting at <paramref name="target"/> must move for width: its
    /// line exceeds the maximum or its code is wider than <see cref="PlacementSyntaxWidthLimit"/>.
    /// </summary>
    internal static bool IsTypeDeclarationPlacementWidthExceeded(
        this FormatContext context,
        SyntaxNode node,
        SyntaxToken target
    ) =>
        context.IsMaxLineLengthExceeded(target, node)
        || context.IsSyntaxLineWidthExceeded(node, target, PlacementSyntaxWidthLimit);

    /// <summary>
    /// Tests whether a base list must move for width, measuring a multiline list that will join on its joined line.
    /// </summary>
    internal static bool IsBasePlacementWidthExceeded(
        this FormatContext context,
        SyntaxNode node,
        BaseListSyntax baseList,
        bool? baseListStaysMultiline
    ) =>
        context.IsTypeDeclarationPlacementWidthExceeded(node, baseList.ColonToken)
        || (
            baseListStaysMultiline == false
            && context.IsMultiline(baseList)
            && (
                context.IsJoinedMaxLineLengthExceeded(baseList.ColonToken, baseList.GetLastToken(), node)
                || context.IsJoinedSyntaxLineWidthExceeded(
                    node,
                    baseList.ColonToken,
                    baseList.GetLastToken(),
                    PlacementSyntaxWidthLimit
                )
            )
        );

    private static bool CanWrapHeaderPart(
        this FormatContext context,
        SyntaxNode node,
        SyntaxToken first,
        SyntaxToken firstHeader,
        SyntaxNode? joiningPart,
        uint indentCount
    )
    {
        if (!context.OnSameLine(context.PreviousToken(first), first))
        {
            return false;
        }

        if (joiningPart is not null && context.IsJoinedPartLineExceeded(first, joiningPart, node) is { } joinedExceeded)
        {
            return joinedExceeded;
        }

        if (!context.IsMaxLineLengthExceeded(first, node))
        {
            return false;
        }

        uint lineIndentCount =
            indentCount
            + (
                context.OnSameLine(firstHeader, first)
                    ? 0u
                    : 1u
            );

        return context.IsMaxLineLengthExceeded(first, node, lineIndentCount);
    }
}
