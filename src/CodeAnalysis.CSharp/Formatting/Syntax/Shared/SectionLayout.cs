using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;

/// <summary>
/// Gaps between sibling entries of one section (members, directives, switch sections, attribute lists) and
/// placement of a declaration's constraint section.
/// </summary>
internal static class SectionLayout
{
    /// <summary>
    /// Ensures a blank line between section entries that require one: different directive or member groups, a
    /// class, or an entry that stays multiline. Directives, attribute lists and single-line members stay grouped.
    /// </summary>
    /// <example><c>void A() { }</c> / <c>void B()</c> / <c>{ }</c> gets a blank line before <c>void B()</c>.</example>
    internal static bool ReformatSectionGaps(
        this FormatContext context,
        IEnumerable<SyntaxNode> entries,
        SyntaxToken preceding = default
    )
    {
        bool changed = false;
        SyntaxNode? previous = null;

        foreach (SyntaxNode entry in entries)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            SyntaxNodeOrToken last =
                previous is not null
                    ? previous
                    : preceding;

            if (last.RawKind != 0 && (previous is null || RequiresGap(context, previous, entry)))
            {
                changed |= context.EnsureBlankLines(last, entry);
            }

            previous = entry;
        }

        return changed;
    }

    /// <summary>
    /// Places constraint clauses after <paramref name="precedingHeader"/> at <paramref name="sectionIndentCount"/>,
    /// each on its own line when there are more than two, the header spans lines, or a clause is or will be
    /// separated.
    /// </summary>
    internal static bool ReformatConstraintSection(
        this FormatContext context,
        SyntaxList<TypeParameterConstraintClauseSyntax> clauses,
        SyntaxToken firstHeaderToken,
        SyntaxNodeOrToken precedingHeader,
        uint sectionIndentCount,
        ParameterListSyntax? emptyJoinList = null
    )
    {
        if (clauses.Count == 0)
        {
            return false;
        }

        bool expanded =
            clauses.Count > 2
            || context.IsMultilineAfterEmptyJoin(firstHeaderToken, FormatContext.LastToken(precedingHeader), emptyJoinList)
            || HasSeparatedClause(context, clauses);

        List<SyntaxNodeOrToken> parts = [precedingHeader];

        foreach (TypeParameterConstraintClauseSyntax clause in clauses)
        {
            parts.Add(clause);
        }

        return context.ReformatBoundaries(parts, BoundaryLayout.Structural(sectionIndentCount, expanded));
    }

    /// <summary>
    /// Moves an inline constraint section to its own lines when its line, joined when its clauses will join,
    /// exceeds the maximum or the placement width.
    /// </summary>
    internal static bool ReformatConstraintSectionForWidth(
        this FormatContext context,
        SyntaxNode node,
        SyntaxList<TypeParameterConstraintClauseSyntax> clauses,
        uint sectionIndentCount
    )
    {
        if (clauses.Count == 0)
        {
            return false;
        }

        SyntaxToken firstWhere = clauses[0].WhereKeyword;
        SyntaxToken lastClauseToken = clauses[clauses.Count - 1].GetLastToken();
        SyntaxToken preceding = context.PreviousToken(firstWhere);

        if (!context.OnSameLine(preceding, firstWhere))
        {
            return false;
        }

        // Clauses kept inline span lines only through breaks their constraints will join.
        bool exceeded =
            context.OnSameLine(firstWhere, lastClauseToken)
                ? context.IsMaxLineLengthExceeded(firstWhere, node)
                    || context.IsSyntaxLineWidthExceeded(node, firstWhere, HeaderWidthLayout.PlacementSyntaxWidthLimit)
                : context.IsJoinedMaxLineLengthExceeded(firstWhere, lastClauseToken, node)
                    || context.IsJoinedSyntaxLineWidthExceeded(
                        node,
                        firstWhere,
                        lastClauseToken,
                        HeaderWidthLayout.PlacementSyntaxWidthLimit
                    );

        if (!exceeded)
        {
            return false;
        }

        List<SyntaxNodeOrToken> parts = [preceding];

        foreach (TypeParameterConstraintClauseSyntax clause in clauses)
        {
            parts.Add(clause);
        }

        return context.ReformatBoundaries(parts, BoundaryLayout.Structural(sectionIndentCount, breakRequired: true));
    }

    /// <summary>
    /// Tests whether the range from <paramref name="first"/> through <paramref name="last"/> spans lines outside an
    /// empty parameter list that will join to <c>()</c>.
    /// </summary>
    internal static bool IsMultilineAfterEmptyJoin(
        this FormatContext context,
        SyntaxToken first,
        SyntaxToken last,
        ParameterListSyntax? list
    ) =>
        list is null
        || list.SpanStart < first.SpanStart
        || list.Span.End > last.Span.End
        || !context.IsSingleLineAfterEmptyJoin(list)
            ? context.SpansLines(first, last)
            : (list.OpenParenToken != first && context.SpansLines(first, list.OpenParenToken))
                || (list.CloseParenToken != last && context.SpansLines(list.CloseParenToken, last));

    /// <summary>
    /// Tests whether the range spans lines outside parts that will join: a single-line-after-join parameter list, a
    /// single-line base list and constraints that will be single-line.
    /// </summary>
    internal static bool IsMultilineAfterJoins(
        this FormatContext context,
        SyntaxToken first,
        SyntaxToken last,
        ParameterListSyntax? list,
        SyntaxList<TypeParameterConstraintClauseSyntax> clauses,
        BaseListSyntax? singleLineBaseList = null
    )
    {
        List<SyntaxNode> joined = [];

        if (list is not null && Contains(list) && context.IsSingleLineAfterEmptyJoin(list))
        {
            joined.Add(list);
        }

        if (singleLineBaseList is not null && Contains(singleLineBaseList))
        {
            joined.Add(singleLineBaseList);
        }

        foreach (TypeParameterConstraintClauseSyntax clause in clauses)
        {
            foreach (TypeParameterConstraintSyntax constraint in clause.Constraints)
            {
                if (Contains(constraint) && !context.WillBeMultiline(constraint))
                {
                    joined.Add(constraint);
                }
            }
        }

        joined.Sort(static (left, right) => left.SpanStart.CompareTo(right.SpanStart));

        SyntaxToken start = first;

        foreach (SyntaxNode child in joined)
        {
            SyntaxToken childFirst = child.GetFirstToken();

            if (childFirst != start && context.SpansLines(start, childFirst))
            {
                return true;
            }

            start = child.GetLastToken();
        }

        return start != last && context.SpansLines(start, last);

        bool Contains(SyntaxNode node) => node.SpanStart >= first.SpanStart && node.Span.End <= last.Span.End;
    }

    /// <summary>
    /// Tests whether a parameter list is single-line, or empty with only whitespace and breaks inside, so it joins
    /// to <c>()</c>.
    /// </summary>
    internal static bool IsSingleLineAfterEmptyJoin(this FormatContext context, ParameterListSyntax list) =>
        !context.IsMultiline(list)
        || (
            list.Parameters.Count == 0
            && context.IsWhitespaceOnlyGap(list.OpenParenToken, list.CloseParenToken)
        );

    private static bool HasSeparatedClause(FormatContext context, SyntaxList<TypeParameterConstraintClauseSyntax> clauses)
    {
        foreach (TypeParameterConstraintClauseSyntax clause in clauses)
        {
            if (context.WillBeMultiline(clause)
                || !context.OnSameLine(context.PreviousToken(clause.WhereKeyword), clause.WhereKeyword)
            )
            {
                return true;
            }
        }

        return false;
    }

    private static bool RequiresGap(FormatContext context, SyntaxNode previous, SyntaxNode following) =>
        (previous, following) switch
        {
            (ExternAliasDirectiveSyntax, ExternAliasDirectiveSyntax) => false,
            (UsingDirectiveSyntax, UsingDirectiveSyntax) => false,
            (SwitchSectionSyntax, SwitchSectionSyntax) =>
                context.StaysMultiline(previous) || context.StaysMultiline(following),
            (AttributeListSyntax, AttributeListSyntax) => false,
            (MemberDeclarationSyntax, MemberDeclarationSyntax) =>
                previous is ClassDeclarationSyntax
                || following is ClassDeclarationSyntax
                || context.StaysMultiline(previous)
                || context.StaysMultiline(following),
            _ => true
        };
}
