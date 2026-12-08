using System.Collections.Generic;
using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;

/// <summary>Places type declaration headers, sections and bodies, then applies their width reductions.</summary>
internal static class TypeDeclarationLayout
{
    /// <summary>Joins whitespace-only breaks before the type parameter list and the primary constructor parameters.</summary>
    internal static void Join(TypeDeclarationSyntax node, FormatContext context)
    {
        _ = context.JoinListOpener(node.Identifier, node.TypeParameterList);

        _ = context.JoinListOpener(
            node.TypeParameterList?.GetLastToken()
            ?? node.Identifier,
            GetParameters(node)
        );
    }

    internal static void Reformat(TypeDeclarationSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        bool? baseStaysMultiline =
            node.BaseList is { } baseList
                ? context.WillBeMultiline(baseList, includeWidth: false)
                : null;

        List<SyntaxToken> prefix = [.. node.Modifiers, node.Keyword];

        if (
            node is RecordDeclarationSyntax {
                ClassOrStructKeyword.RawKind: not 0
            } record
        )
        {
            prefix.Add(record.ClassOrStructKeyword);
        }

        ReformatStructure(node, context, prefix, indent, baseStaysMultiline);

        if (node.OpenBraceToken.RawKind != 0
            && context.OnSameLine(GetLastHeaderPart(node), node.OpenBraceToken)
            && context.IsMaxLineLengthExceeded(node.OpenBraceToken, node)
            && context.ReformatBoundary(
                GetLastHeaderPart(node),
                node.OpenBraceToken,
                BoundaryLayout.Structural(indent, true)
            )
        )
        {
            ReformatStructure(node, context, prefix, indent, baseStaysMultiline);
        }

        bool sectionChanged =
            context.ReformatConstraintSectionForWidth(
                node,
                node.ConstraintClauses,
                GetSectionIndent(node, context, indent)
            );

        bool baseChanged = ReformatBasePlacement(node, context, indent, baseStaysMultiline, forWidth: true);
        bool identifierChanged = ReformatIdentifierForWidth(node, context, prefix, indent);
        bool prefixChanged = context.ReformatHeaderPrefixForWidth(node, prefix, node.Identifier, indent + 1);

        if (sectionChanged
            || baseChanged
            || identifierChanged
            || prefixChanged
        )
        {
            ReformatStructure(node, context, prefix, indent, baseStaysMultiline);
        }
    }

    private static void ReformatStructure(
        TypeDeclarationSyntax node,
        FormatContext context,
        List<SyntaxToken> prefix,
        uint indent,
        bool? baseStaysMultiline
    )
    {
        ParameterListSyntax? parameters = GetParameters(node);

        List<SyntaxNodeOrToken> header = [];

        foreach (SyntaxToken token in prefix)
        {
            header.Add(token);
        }

        header.Add(node.Identifier);

        if (node.TypeParameterList is { } typeParameters)
        {
            header.Add(typeParameters);
        }

        if (parameters is not null)
        {
            header.Add(parameters);
        }

        _ = context.ReformatBoundaries(
            header,
            BoundaryLayout.Structural(indent + 1, false)
        );

        _ = ReformatBasePlacement(node, context, indent, baseStaysMultiline);

        _ = context.ReformatConstraintSection(
            node.ConstraintClauses,
            prefix[0],
            node.BaseList?.AsSyntaxNodeOrToken()
            ?? GetHeaderBeforeBase(node),
            GetSectionIndent(node, context, indent)
        );

        SyntaxNodeOrToken lastHeader = GetLastHeaderPart(node);

        if (node.OpenBraceToken.RawKind != 0)
        {
            bool headerMultiline =
                context.SpansLines(prefix[0], context.LastToken(lastHeader));

            ReformatBody(
                context,
                lastHeader,
                node.OpenBraceToken,
                node.CloseBraceToken,
                node.Members,
                indent,
                headerMultiline
            );
        }

        if (node.SemicolonToken.RawKind != 0)
        {
            SyntaxNodeOrToken previous =
                node.CloseBraceToken.RawKind != 0
                    ? node.CloseBraceToken
                    : lastHeader;

            _ = context.ReformatBoundary(
                previous,
                node.SemicolonToken,
                BoundaryLayout.Structural(indent, false)
            );
        }

        if (node.AttributeLists.Count > 0)
        {
            bool multiline =
                context.SpansLines(prefix[0], node.GetLastToken());

            _ = context.ReformatAttributeSequence(node, indent, multiline);
        }
    }

    internal static void ReformatBody(
        FormatContext context,
        SyntaxNodeOrToken header,
        SyntaxToken opener,
        SyntaxToken closer,
        SyntaxList<MemberDeclarationSyntax> members,
        uint indent,
        bool headerMultiline
    )
    {
        bool bodyMultiline = context.SpansLines(opener, closer);

        _ = context.ReformatBoundary(
            header,
            opener,
            BoundaryLayout.Structural(
                indent,
                members.Count > 0
                || headerMultiline
                || bodyMultiline
            )
        );

        if (members.Count > 0)
        {
            _ = context.ReformatBoundary(
                opener,
                members[0],
                BoundaryLayout.BlockStart(indent + 1)
            );

            _ = context.ReformatBoundaries(
                members,
                BoundaryLayout.Grouped(indent + 1, breakRequired: true)
            );

            _ = context.ReformatSectionGaps(members);

            _ = context.ReformatBoundary(
                members.Last(),
                closer,
                BoundaryLayout.BlockEnd(indent, indent + 1)
            );
        }
        else
        {
            _ = context.ReformatBoundary(
                opener,
                closer,
                BoundaryLayout.EmptyBlock(indent, indent + 1, bodyMultiline)
            );
        }
    }

    private static bool ReformatBasePlacement(
        TypeDeclarationSyntax node,
        FormatContext context,
        uint indent,
        bool? baseStaysMultiline,
        bool forWidth = false
    )
    {
        if (node.BaseList is not { } list)
        {
            return false;
        }

        SyntaxNodeOrToken previous = GetHeaderBeforeBase(node);

        bool trailingColon =
            context.OnSameLine(previous, list.ColonToken)
            && context.GetTrailingTrivia(list.ColonToken)
                .Any(GapTable.ContainsLineBreak);

        bool required =
            !trailingColon
            && (
                context.SpansLines(
                    context.GetFirstHeaderToken(node),
                    context.LastToken(previous)
                )
                || baseStaysMultiline == true
                || (
                    forWidth
                    && (
                        context.IsMaxLineLengthExceeded(list.ColonToken, node)
                        || context.IsSyntaxWidthExceeded(
                            list.ColonToken,
                            list.GetLastToken(),
                            HeaderWidthLayout.PlacementSyntaxWidthLimit
                        )
                    )
                )
            );

        return context.ReformatBoundary(
            previous,
            list,
            BoundaryLayout.Structural(
                GetSectionIndent(node, context, indent),
                required
            )
        );
    }

    private static bool ReformatIdentifierForWidth(
        TypeDeclarationSyntax node,
        FormatContext context,
        List<SyntaxToken> prefix,
        uint indent
    )
    {
        SyntaxToken previous = prefix[prefix.Count - 1];

        if (!context.OnSameLine(previous, node.Identifier)
            || !context.IsMaxLineLengthExceeded(node.Identifier, node)
            || context.FollowsNarrowLeftPart(node.Identifier)
        )
        {
            return false;
        }

        uint headerIndent =
            context.OnSameLine(prefix[0], previous)
                ? indent
                : indent + 1;

        return
            (
                GetParameters(node) is not { } parameters
                || !context.FitsAfterParameterChopping(parameters, node, previous, headerIndent)
            )
            && context.ReformatBoundary(
                previous,
                node.Identifier,
                BoundaryLayout.Structural(indent + 1, true)
            );
    }

    private static ParameterListSyntax? GetParameters(TypeDeclarationSyntax node) =>
        node is InterfaceDeclarationSyntax
            ? null
            : node.ParameterList;

    private static SyntaxNodeOrToken GetHeaderBeforeBase(TypeDeclarationSyntax node) =>
        GetParameters(node)?.AsSyntaxNodeOrToken()
        ?? node.TypeParameterList?.AsSyntaxNodeOrToken()
        ?? node.Identifier;

    private static SyntaxNodeOrToken GetLastHeaderPart(TypeDeclarationSyntax node) =>
        node.ConstraintClauses.Count > 0
            ? node.ConstraintClauses.Last()
            : node.BaseList?.AsSyntaxNodeOrToken()
                ?? GetHeaderBeforeBase(node);

    private static uint GetSectionIndent(TypeDeclarationSyntax node, FormatContext context, uint indent) =>
        indent
        + (
            context.OnSameLine(
                context.GetFirstHeaderToken(node),
                node.Identifier
            )
                ? 1u
                : 2u
        );

    internal static (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        BaseTypeDeclarationSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    )
    {
        if (parent is RecordDeclarationSyntax
            && child.Kind()
                is SyntaxKind.OpenBraceToken
                or SyntaxKind.CloseBraceToken
                or SyntaxKind.SemicolonToken
        )
        {
            return (parent, 0u);
        }

        if (context.GetAttachedChildBaseline(parent, child) is { } attached)
        {
            return attached;
        }

        if (child.IsKind(SyntaxKind.BaseList))
        {
            return context.IsLineLeading(child)
                ? (parent.Identifier, 1u)
                : (
                    ChildBaselines.GetPrecedingDirectComponent(parent, child),
                    0u
                );
        }

        if (child == parent.Identifier)
        {
            return (
                parent,
                context.OnSameLine(
                    context.GetFirstHeaderToken(parent),
                    parent.Identifier
                )
                    ? 0u
                    : 1u
            );
        }

        return context.GetDefaultChildBaseline(parent, child);
    }
}
