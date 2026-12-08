using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;

/// <summary>Placement of a host's attribute lists relative to each other and to the code after them.</summary>
internal static class AttributeLayout
{
    /// <summary>
    /// Places a host's attribute lists: one per line, followed by the host on its own line, when the host is
    /// multiline or the first list's line is too wide; otherwise authored placement is kept unless already split.
    /// </summary>
    /// <example><c>[A] void M() { x(); }</c> becomes <c>[A]</c> / <c>void M() ...</c>.</example>
    internal static bool ReformatAttributeSequence(
        this FormatContext context,
        SyntaxNode node,
        uint indentCount,
        bool? hostMultiline = null
    )
    {
        SyntaxList<AttributeListSyntax> lists = node.GetAttributeLists();

        if (lists.Count == 0)
        {
            return false;
        }

        bool splitForWidth = context.WillSplitAttributeSequence(node, includeWidth: true);

        bool multilineHost =
            node is not CompilationUnitSyntax
            && (
                hostMultiline
                ?? context.SpansLines(
                    context.NextToken(lists[lists.Count - 1].CloseBracketToken),
                    node.GetLastToken()
                )
            );

        return context.NormalizeAttributeSequence(
            node,
            indentCount,
            multilineHost || splitForWidth
        );
    }

    /// <summary>
    /// Tests whether <paramref name="node"/>'s attribute sequence will split onto its own lines for width: either
    /// exceeding <c>max_line_length</c> or exceeding the 50-column declaration-placement syntax width limit.
    /// </summary>
    internal static bool WillSplitAttributeSequence(
        this FormatContext context,
        SyntaxNode node,
        bool includeWidth,
        bool requireLeading = false
    )
    {
        SyntaxList<AttributeListSyntax> lists = node.GetAttributeLists();

        if (lists.Count == 0
            || (
                requireLeading
                && !context.IsLeading(node)
            )
        )
        {
            return false;
        }

        return
            context.IsSyntaxLineWidthExceeded(
                node,
                lists[0].OpenBracketToken,
                HeaderWidthLayout.PlacementSyntaxWidthLimit
            )
            || (
                includeWidth
                && context.IsAttributeLineLengthExceeded(node, lists[0])
            );
    }

    /// <summary>
    /// Places attribute lists and the following host code at <paramref name="indentCount"/>, each on its own line
    /// when required or when the sequence already spans lines.
    /// </summary>
    internal static bool NormalizeAttributeSequence(
        this FormatContext context,
        SyntaxNode node,
        uint indentCount,
        bool breakRequired = false
    )
    {
        SyntaxList<AttributeListSyntax> lists = node.GetAttributeLists();

        if (lists.Count == 0)
        {
            return false;
        }

        SyntaxToken last = lists[lists.Count - 1].CloseBracketToken;
        SyntaxToken following = last.GetNextToken();

        bool hasFollowing =
            following.RawKind != 0
            && !following.IsKind(SyntaxKind.EndOfFileToken);

        SyntaxToken end =
            hasFollowing
                ? following
                : last;

        bool split =
            breakRequired
            || !context.OnSameLine(lists[0].OpenBracketToken, end);

        List<SyntaxNodeOrToken> parts = [];

        foreach (AttributeListSyntax list in lists)
        {
            parts.Add(list);
        }

        if (hasFollowing)
        {
            parts.Add(following);
        }

        // Declaration attributes keep no blank lines before the declaration; file-level attributes keep grouping.
        return context.ReformatBoundaries(
            parts,
            node is CompilationUnitSyntax
                ? BoundaryLayout.Grouped(indentCount, split)
                : BoundaryLayout.Structural(indentCount, split)
        );
    }

    /// <summary>
    /// Tests the first attribute list's line: bounded to the host for declarations, the full line otherwise.
    /// </summary>
    internal static bool IsAttributeLineLengthExceeded(
        this FormatContext context,
        SyntaxNode host,
        AttributeListSyntax list
    ) =>
        host
            is MemberDeclarationSyntax
            or LocalFunctionStatementSyntax
            or AccessorDeclarationSyntax
            ? context.IsMaxLineLengthExceeded(list.OpenBracketToken, host)
            : context.IsMaxLineLengthExceeded(list.OpenBracketToken);
}
