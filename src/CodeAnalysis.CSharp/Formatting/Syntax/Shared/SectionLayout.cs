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
    /// class, a <c>using</c> local declaration adjacent to a non-<c>using</c> entry, or an entry that stays multiline.
    /// Directives, attribute lists, consecutive single-line <c>using</c> local declarations, and single-line members
    /// stay grouped.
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

            if (last.RawKind != 0
                && (
                    previous is null
                    || RequiresGap(context, previous, entry)
                )
            )
            {
                changed |= context.EnsureBlankLines(last, entry);
            }

            previous = entry;
        }

        return changed;
    }

    /// <summary>
    /// Places constraint clauses after <paramref name="precedingHeader"/> at <paramref name="sectionIndentCount"/>,
    /// each on its own line when there are more than one, the header spans lines, or a clause is or will be
    /// separated.
    /// </summary>
    internal static bool ReformatConstraintSection(
        this FormatContext context,
        SyntaxList<TypeParameterConstraintClauseSyntax> clauses,
        SyntaxToken firstHeaderToken,
        SyntaxNodeOrToken precedingHeader,
        uint sectionIndentCount
    )
    {
        if (clauses.Count == 0)
        {
            return false;
        }

        bool expanded =
            clauses.Count > 1
            || context.SpansLines(
                firstHeaderToken,
                context.LastToken(precedingHeader)
            )
            || HasSeparatedClause(context, clauses);

        List<SyntaxNodeOrToken> parts = [precedingHeader];

        foreach (TypeParameterConstraintClauseSyntax clause in clauses)
        {
            parts.Add(clause);
        }

        return context.ReformatBoundaries(
            parts,
            BoundaryLayout.Structural(sectionIndentCount, expanded)
        );
    }

    /// <summary>
    /// Moves an inline constraint section to its own lines when its line exceeds the maximum or the placement width.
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

        bool exceeded =
            context.OnSameLine(firstWhere, lastClauseToken)
            && (
                context.IsMaxLineLengthExceeded(firstWhere, node)
                || context.IsSyntaxWidthExceeded(
                    firstWhere,
                    lastClauseToken,
                    HeaderWidthLayout.PlacementSyntaxWidthLimit
                )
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

        return context.ReformatBoundaries(
            parts,
            BoundaryLayout.Structural(sectionIndentCount, breakRequired: true)
        );
    }

    private static bool HasSeparatedClause(
        FormatContext context,
        SyntaxList<TypeParameterConstraintClauseSyntax> clauses
    )
    {
        foreach (TypeParameterConstraintClauseSyntax clause in clauses)
        {
            if (context.WillBeMultiline(clause)
                || !context.OnSameLine(
                    context.PreviousToken(clause.WhereKeyword),
                    clause.WhereKeyword
                )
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
            (
                ExternAliasDirectiveSyntax,
                ExternAliasDirectiveSyntax
            )
                => false,

            (UsingDirectiveSyntax, UsingDirectiveSyntax) => false,

            (SwitchSectionSyntax, SwitchSectionSyntax) =>
                context.StaysMultiline(previous)
                || context.StaysMultiline(following),

            (AttributeListSyntax, AttributeListSyntax) => false,

            (GlobalStatementSyntax, GlobalStatementSyntax) =>
                StatementLayout.RequiresGap(context, previous, following),

            (MemberDeclarationSyntax, MemberDeclarationSyntax) =>
                previous is ClassDeclarationSyntax
                || following is ClassDeclarationSyntax
                || StatementLayout.IsUsingLocalDeclaration(previous)
                || StatementLayout.IsUsingLocalDeclaration(following)
                || context.StaysMultiline(previous)
                || context.StaysMultiline(following),

            _ => true
        };
}
