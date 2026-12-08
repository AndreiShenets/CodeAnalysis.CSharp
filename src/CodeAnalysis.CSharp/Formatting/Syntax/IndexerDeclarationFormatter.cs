using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using HeaderPrediction = AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared.HeaderPrediction;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Formats indexer-owned header, bracket-list attachment, attribute, accessor-list start, arrow start and
/// terminator boundaries. Applies attribute/arrow reductions and places a compact accessor list that will
/// expand before measuring earlier header parts. A fitting prefix through '[' leaves header placement to
/// the bracket list's independent chopping. Otherwise moves the name with its attached list, the type and
/// finally modifiers from right to left, remeasuring after each step. A fitting compact accessor list
/// sharing the header prevents unnecessary header moves.
/// Child interiors remain opaque; their formatters run only through ordinary traversal.
/// </summary>
/// <example>At declaration level 1, with max_line_length = 30 and default indentation:
/// <code>
/// // Before:
/// class C
/// {
///     public virtual decimal this[int i]
///     {
///         get =&gt; 0;
///     }
/// }
/// // After (both lines fit; the attached list remains compact):
/// class C
/// {
///     public virtual decimal
///         this[int i]
///     {
///         get =&gt; 0;
///     }
/// }
/// </code></example>
internal sealed class IndexerDeclarationFormatter : SyntaxFormatter<IndexerDeclarationSyntax>
{
    internal static IndexerDeclarationFormatter Instance { get; } = new();

    protected override void Join(IndexerDeclarationSyntax node, FormatContext context)
    {
        _ = context.JoinWhitespaceOnly(node.ThisKeyword, node.ParameterList, InlineSeparator.None);
    }

    protected override void ReformatLayout(IndexerDeclarationSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);

        // Read on the registered node, without a maximum width: a type whose only breaks its owners will join
        // keeps the header together, and width reductions stay with the header's own steps.
        bool typeStaysMultiline =
            context.WillBeMultiline(node.Type, includeWidth: false);

        HeaderPrediction prediction =
            context.PredictHeader(node, GetFirstHeaderToken(node));

        uint parameterListIndentCount = context.GetBaseline(node.ParameterList);

        ReformatStructure(
            node,
            context,
            indentCount,
            typeStaysMultiline,
            prediction,
            parameterListIndentCount
        );

        // A compact list's own width expansion belongs to the accessor-list owner; header breaks
        // would only move the intact list below the header.
        if (HasCompactAccessorListOnHeaderLine(node, context))
        {
            return;
        }

        if (
            context.FitsAfterParameterChopping(
                node.ParameterList,
                node,
                GetFirstHeaderToken(node),
                indentCount
            )
        )
        {
            return;
        }

        if (CanWrap(node, context, GetNameToken(node), indentCount))
        {
            bool nameChanged =
                ReformatNamePlacement(node, context, indentCount);

            // The parameter list now continues the moved name's line, one level in.
            if (nameChanged)
            {
                parameterListIndentCount = indentCount + 1;
            }

            ReformatStructure(
                node,
                context,
                indentCount,
                typeStaysMultiline,
                prediction,
                parameterListIndentCount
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
                prediction,
                parameterListIndentCount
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
                prediction,
                parameterListIndentCount
            );
        }
    }

    private static void ReformatStructure(
        IndexerDeclarationSyntax node,
        FormatContext context,
        uint indentCount,
        bool typeStaysMultiline,
        HeaderPrediction prediction,
        uint parameterListIndentCount
    )
    {
        _ = ReformatHeader(node, context, indentCount, typeStaysMultiline);

        _ = ReformatSemicolonBoundary(node, context, indentCount);

        _ = context.ReformatAttributeSequence(node, indentCount);

        if (node.AccessorList is { } accessorList)
        {
            _ = ReformatChildStart(
                node,
                context,
                accessorList,
                indentCount,
                prediction.HeaderPartStaysMultiline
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
            // After a multiline signature, a compact clause continues the line where the bracket list starts.
            bool multilineSignature =
                prediction.SignatureStaysMultiline
                && context.HasMultilineSignature(node);

            _ = ReformatChildStart(
                node,
                context,
                expressionBody,
                (
                    multilineSignature
                        ? parameterListIndentCount
                        : indentCount
                )
                + 1,
                (
                    multilineSignature
                    && !context.WillBeMultiline(expressionBody, includeWidth: false)
                )
                || IsJoinedArrowClauseOverWidth(node, context, expressionBody)
            );

            // A parameter list whose line still exceeds once the arrow moves will chop as a child, so the arrow
            // already continues the line where the list starts.
            if (!multilineSignature
                && node.ParameterList.Parameters.Count > 0
                && context.IsMaxLineLengthExceeded(node.ParameterList.OpenBracketToken)
                && node.ExpressionBody is { } placed
            )
            {
                _ =
                    ReformatChildStart(
                        node,
                        context,
                        placed,
                        parameterListIndentCount + 1,
                        !context.WillBeMultiline(placed, includeWidth: false)
                    );
            }
        }

        _ = context.ReformatAttributeSequence(node, indentCount);
    }

    private static SyntaxToken GetFirstHeaderToken(IndexerDeclarationSyntax node) =>
        node.Modifiers.Count > 0
            ? node.Modifiers[0]
            : node.Type.GetFirstToken();

    private static SyntaxToken GetNameToken(IndexerDeclarationSyntax node) =>
        node.ExplicitInterfaceSpecifier?.GetFirstToken()
        ?? node.ThisKeyword;

    private static bool HasCompactAccessorListOnHeaderLine(IndexerDeclarationSyntax node, FormatContext context) =>
        node.AccessorList is { } accessorList
        && !context.WillBeMultiline(accessorList, includeWidth: false)
        && context.OnSameLine(node.ParameterList.CloseBracketToken, accessorList.OpenBraceToken);

    private static bool IsJoinedArrowClauseOverWidth(
        IndexerDeclarationSyntax node,
        FormatContext context,
        ArrowExpressionClauseSyntax clause
    ) =>
        context.OnSameLine(
            clause.ArrowToken,
            clause.Expression.GetFirstToken()
        )
        && context.IsMaxLineLengthExceeded(clause.ArrowToken, node);

    private static bool CanWrap(
        IndexerDeclarationSyntax node,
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
        IndexerDeclarationSyntax node,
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
                ?? node.ThisKeyword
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
                ?? node.ThisKeyword
            );

            bool typeChanged =
                context.ReformatBoundaries(
                    typeComponents,
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: true)
                );

            changed |= typeChanged;
        }

        bool openerChanged =
            context.ReformatBoundaries(
                [node.ThisKeyword, node.ParameterList],
                BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: false)
            );

        changed |= headerStartChanged || openerChanged;

        if (node.ExplicitInterfaceSpecifier is null)
        {
            return changed;
        }

        // The specifier's starting line is the indexer line or an ordinary continuation line.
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

        bool thisChanged =
            context.ReformatBoundaries(
                [
                    node.ExplicitInterfaceSpecifier,
                    node.ThisKeyword
                ],
                BoundaryLayout.Structural(indentCount: specifierIndentCount + 1, breakRequired: false)
            );

        return changed || thisChanged;
    }

    private static bool ReformatNamePlacement(IndexerDeclarationSyntax node, FormatContext context, uint indentCount) =>
        context.ReformatBoundaries(
            [
                node.Type,
                node.ExplicitInterfaceSpecifier?.AsSyntaxNodeOrToken()
                ?? node.ThisKeyword
            ],
            BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: true)
        );

    private static bool ReformatTypePlacement(IndexerDeclarationSyntax node, FormatContext context, uint indentCount) =>
        context.ReformatBoundaries(
            [node.Modifiers.Last(), node.Type],
            BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: true)
        );

    private static bool ReformatModifierPlacement(
        IndexerDeclarationSyntax node,
        FormatContext context,
        int index,
        uint indentCount
    ) =>
        context.ReformatBoundaries(
            [node.Modifiers[index - 1], node.Modifiers[index]],
            BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: true)
        );

    private static bool ReformatChildStart(
        IndexerDeclarationSyntax node,
        FormatContext context,
        SyntaxNode child,
        uint childIndentCount,
        bool newLineRequired
    ) =>
        context.ReformatBoundaries(
            [node.ParameterList.CloseBracketToken, child],
            BoundaryLayout.Structural(childIndentCount, newLineRequired)
        );

    private static bool ReformatSemicolonBoundary(
        IndexerDeclarationSyntax node,
        FormatContext context,
        uint indentCount
    ) =>
        node.ExpressionBody is not null
        && !node.SemicolonToken.IsMissing
        && context.ReformatBoundary(
            node.ExpressionBody.GetLastToken(),
            node.SemicolonToken,
            BoundaryLayout.Structural(indentCount, breakRequired: false)
        );

    protected override void NormalizeInlineSpacing(IndexerDeclarationSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        IndexerDeclarationSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when left.Is(node.Type) => InlineSeparator.Space,
            _ when left.Is(node.ThisKeyword) => InlineSeparator.None,
            _ when left.Is(node.ParameterList) => InlineSeparator.Space,
            _ when left.Is(node.ExpressionBody) => InlineSeparator.None,

            _ when left.Is(node.ExplicitInterfaceSpecifier)
                => InlineSeparator.None,

            _ when left.IsIn(node.AttributeLists) => InlineSeparator.Space,
            _ => null
        };

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        IndexerDeclarationSyntax parent,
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

        if (child.IsKind(SyntaxKind.ThisKeyword))
        {
            return context.IsLineLeading(child)
                ? (parent, 1u)
                : (parent.Type, 0u);
        }

        if (child.IsKind(SyntaxKind.BracketedParameterList))
        {
            return context.IsLineLeading(child)
                ? (parent, 1u)
                : (parent.ThisKeyword, 0u);
        }

        if (context.GetAttachedChildBaseline(parent, child) is { } attached)
        {
            return attached;
        }

        if (child.IsKind(SyntaxKind.ArrowExpressionClause)
            && context.IsLineLeading(child)
            && DeclarationLayout.GetSignatureList(parent) is { } signatureList
            && context.HasMultilineSignature(parent)
        )
        {
            return (signatureList, 1);
        }

        return context.GetDefaultChildBaseline(parent, child);
    }
}
