using System;
using System.Collections.Generic;
using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Formats method-owned header, attribute, constraint-start, body-start and terminator boundaries.
/// Applies body and section width reductions, then moves the name, the return type and modifiers
/// after the first one, right to left, as needed.
/// A fitting prefix through a compact nonempty parameter opener leaves header placement unchanged
/// for the parameter owner's independent chopping; it does not force or remember that chopping.
/// Child interiors remain opaque; their formatters run only through ordinary traversal.
/// </summary>
/// <example>At declaration level 1, with max_line_length = 25 and default indentation:
/// <code>
/// // Before:
/// class C
/// {
///     public static void M() { }
/// }
/// // After:
/// class C
/// {
///     public static void
///         M()
///     { }
/// }
/// </code></example>
internal sealed class MethodDeclarationFormatter : SyntaxFormatter<MethodDeclarationSyntax>
{
    internal static MethodDeclarationFormatter Instance { get; } = new();

    protected override void Join(MethodDeclarationSyntax node, FormatContext context)
    {
        _ = context.JoinListOpener(node.Identifier, node.TypeParameterList);

        _ = context.JoinListOpener(
            node.TypeParameterList?.GetLastToken()
            ?? node.Identifier,
            node.ParameterList
        );
    }

    protected override void ReformatLayout(MethodDeclarationSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);
        uint parameterListIndentCount = context.GetBaseline(node.ParameterList);

        // Read on the registered node, without a maximum width: a header that spans lines only through breaks its
        // parts' owners will join, such as Task / <int>, keeps its arrow or compact body.
        bool headerStaysMultiline =
            context.IsMultilineByDefault(node, includeWidth: false);

        // Predicted on the original clause: a clause whose expression will become multiline is not compact. Width
        // only makes it multiline when the clause, moved intact to the header baseline + 1, still does not fit.
        // After a multiline signature the clause moves intact to its own line, where the clause's own width
        // reductions apply, so its current line does not decide.
        bool expressionBodyWillBeMultiline =
            node.ExpressionBody is { } clause
            && (
                context.WillBeMultiline(clause, includeWidth: false)
                || (
                    !(
                        headerStaysMultiline
                        && context.HasMultilineSignature(node)
                    )
                    && !FitsIntactClause(node, context, clause, indentCount + 1)
                    && context.WillBeMultiline(clause)
                )
            );

        // A return type its own rules will expand, such as a tuple over the compact threshold, separates before its
        // interior is placed, so the interior starts at the separated level. Asked without a maximum width, the
        // type's width reductions stay right to left after the header's.
        bool returnTypeWillBeMultiline =
            context.WillBeMultiline(node.ReturnType, includeWidth: false);

        ReformatStructure(
            node,
            context,
            indentCount,
            parameterListIndentCount,
            expressionBodyWillBeMultiline,
            returnTypeWillBeMultiline,
            headerStaysMultiline
        );

        bool sectionChanged =
            context.ReformatConstraintSectionForWidth(
                node,
                node.ConstraintClauses,
                GetSectionIndentCount(node, context, indentCount)
            );

        if (sectionChanged)
        {
            ReformatStructure(
                node,
                context,
                indentCount,
                parameterListIndentCount,
                expressionBodyWillBeMultiline,
                returnTypeWillBeMultiline
            );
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

        // A trailing arrow whose expression will be multiline moves that expression below it first, from the
        // right; header parts move only when the line through the arrow still exceeds width.
        if (expressionBodyWillBeMultiline
            && node.ExpressionBody is { } expressionBody
            && context.OnSameLine(
                GetFirstHeaderToken(node),
                expressionBody.ArrowToken
            )
            && !context.IsMaxLineLengthExceeded(
                GetFirstHeaderToken(node),
                node,
                indentCount,
                expressionBody.ArrowToken
            )
        )
        {
            return;
        }

        SyntaxToken name =
            node.ExplicitInterfaceSpecifier?.GetFirstToken()
            ?? node.Identifier;

        if (CanWrap(node, context, name, indentCount))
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
                parameterListIndentCount,
                expressionBodyWillBeMultiline,
                returnTypeWillBeMultiline
            );
        }

        if (node.Modifiers.Count > 0
            && CanWrap(
                node,
                context,
                node.ReturnType.GetFirstToken(),
                indentCount
            )
        )
        {
            _ = ReformatReturnTypePlacement(node, context, indentCount);

            ReformatStructure(
                node,
                context,
                indentCount,
                parameterListIndentCount,
                expressionBodyWillBeMultiline,
                returnTypeWillBeMultiline
            );
        }

        // Modifiers wrap only once the return type no longer shares the first header line.
        bool returnTypeSeparated =
            node.Modifiers.Count > 0
            && !context.OnSameLine(
                node.Modifiers[node.Modifiers.Count - 1],
                node.ReturnType.GetFirstToken()
            );

        for (int index = node.Modifiers.Count - 1; returnTypeSeparated && index > 0; index--)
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
                parameterListIndentCount,
                expressionBodyWillBeMultiline,
                returnTypeWillBeMultiline
            );
        }
    }

    private static void ReformatStructure(
        MethodDeclarationSyntax node,
        FormatContext context,
        uint indentCount,
        uint parameterListIndentCount,
        bool expressionBodyWillBeMultiline,
        bool returnTypeWillBeMultiline,
        bool headerStaysMultiline = true
    )
    {
        _ = ReformatHeader(node, context, indentCount, returnTypeWillBeMultiline);

        if (node.Body is null)
        {
            _ = ReformatSemicolonBoundary(node, context, indentCount);
        }

        _ = ReformatAttributePlacement(node, context, indentCount);

        if (node.Body is not null)
        {
            bool separate =
                (
                    headerStaysMultiline
                    && HasMultilineHeaderOrBody(node, context)
                )
                || context.IsMaxLineLengthExceeded(node.Body.GetFirstToken(), node);

            _ = ReformatBodyPlacement(node, context, indentCount, separate);
        }
        else if (node.ExpressionBody is not null)
        {
            // An already separated expression belongs to the clause's interior layout.
            // Move a compact clause intact before considering earlier header boundaries.
            // After a multiline signature, it continues the line where the parameter list starts.
            bool multilineSignature =
                headerStaysMultiline
                && context.HasMultilineSignature(node);

            bool compactClause =
                context.OnSameLine(
                    node.ExpressionBody.ArrowToken,
                    node.ExpressionBody.Expression.GetFirstToken()
                )
                && !expressionBodyWillBeMultiline;

            bool separate =
                HasExpandedConstraintSection(node, context)
                || (
                    compactClause
                    && (
                        multilineSignature
                        || context.IsMaxLineLengthExceeded(node.ExpressionBody.GetFirstToken(), node)
                    )
                );

            _ = ReformatExpressionBodyPlacement(
                node,
                context,
                multilineSignature
                    ? parameterListIndentCount
                    : indentCount,
                separate
            );

            // A parameter list whose line still exceeds once the arrow moves will chop as a child, so the arrow
            // already continues the line where the list starts.
            if (!multilineSignature
                && node.ParameterList.Parameters.Count > 0
                && context.WillBeMultiline(node.ParameterList)
            )
            {
                _ = ReformatExpressionBodyPlacement(node, context, parameterListIndentCount, compactClause);
            }
        }

        _ = ReformatAttributePlacement(node, context, indentCount);
    }

    private static uint GetSectionIndentCount(MethodDeclarationSyntax node, FormatContext context, uint indentCount) =>
        GetIdentifierIndentCount(node, context, indentCount) + 1;

    private static uint GetIdentifierIndentCount(MethodDeclarationSyntax node, FormatContext context, uint indentCount)
    {
        SyntaxToken name =
            node.ExplicitInterfaceSpecifier?.GetFirstToken()
            ?? node.Identifier;

        bool continuedName =
            !context.OnSameLine(GetFirstHeaderToken(node), name);

        bool specifiedContinuation =
            node.ExplicitInterfaceSpecifier is { } specifier
            && (
                context.IsLeading(node.Identifier)
                || context.IsLeading(specifier.GetLastToken())
            );

        return indentCount
            + (continuedName ? 1u : 0u)
            + (specifiedContinuation ? 1u : 0u);
    }

    private static bool CanWrap(
        MethodDeclarationSyntax node,
        FormatContext context,
        SyntaxToken first,
        uint indentCount
    )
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

    private static SyntaxToken GetFirstHeaderToken(MethodDeclarationSyntax node) =>
        node.Modifiers.Count > 0
            ? node.Modifiers[0]
            : node.ReturnType.GetFirstToken();

    private static bool ReformatAttributePlacement(
        MethodDeclarationSyntax node,
        FormatContext context,
        uint indentCount
    ) =>
        context.ReformatAttributeSequence(
            node,
            indentCount,
            node.AttributeLists.Count > 0
                ? HasMultilineHeaderOrBody(node, context)
                : null
        );

    private static bool HasMultilineHeaderOrBody(MethodDeclarationSyntax node, FormatContext context) =>
        context.SpansLines(GetFirstHeaderToken(node), node.GetLastToken());

    private static bool HasExpandedConstraintSection(MethodDeclarationSyntax node, FormatContext context) =>
        node.ConstraintClauses.Any(
            clause =>
                !context.OnSameLine(
                    clause.WhereKeyword
                        .GetPreviousToken(),
                    clause.WhereKeyword
                )
        );

    private static bool ReformatHeader(
        MethodDeclarationSyntax node,
        FormatContext context,
        uint indentCount,
        bool returnTypeWillBeMultiline = false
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

        List<SyntaxNodeOrToken> components = [.. node.Modifiers, node.ReturnType];

        if (node.ExplicitInterfaceSpecifier is not null)
        {
            components.Add(node.ExplicitInterfaceSpecifier);
        }

        if (node.ExplicitInterfaceSpecifier is null)
        {
            components.Add(node.Identifier);

            if (node.TypeParameterList is not null)
            {
                components.Add(node.TypeParameterList);
            }

            components.Add(node.ParameterList);
        }

        bool changed =
            context.ReformatBoundaries(
                components,
                BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: false)
            );

        changed |= headerStartChanged;

        if (node.ReturnType is not RefTypeSyntax
            && returnTypeWillBeMultiline
        )
        {
            List<SyntaxNodeOrToken> typeComponents = [];

            if (node.Modifiers.Count > 0)
            {
                typeComponents.Add(node.Modifiers.Last());
            }

            typeComponents.Add(node.ReturnType);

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

        if (node.ExplicitInterfaceSpecifier is not null)
        {
            bool nameChanged =
                ReformatSpecifiedName(node, context, indentCount);

            changed |= nameChanged;
        }

        if (node.ConstraintClauses.Count == 0)
        {
            return changed;
        }

        // Normalize the preceding header first: introduced comment breaks also require expansion.
        // Every clause shares the identifier's continuation baseline; interiors remain delegated.

        bool constraintsChanged =
            context.ReformatConstraintSection(
                node.ConstraintClauses,
                GetFirstHeaderToken(node),
                node.ParameterList,
                GetSectionIndentCount(node, context, indentCount)
            );

        return changed || constraintsChanged;
    }

    private static bool ReformatSpecifiedName(MethodDeclarationSyntax node, FormatContext context, uint indentCount)
    {
        ExplicitInterfaceSpecifierSyntax specifier =
            node.ExplicitInterfaceSpecifier
            ?? throw new InvalidOperationException();

        uint specifierIndentCount =
            indentCount
            + (
                context.OnSameLine(
                    GetFirstHeaderToken(node),
                    specifier.GetFirstToken()
                )
                    ? 0u
                    : 1u
            );

        bool identifierChanged =
            context.ReformatBoundaries(
                [specifier, node.Identifier],
                BoundaryLayout.Structural(specifierIndentCount + 1, breakRequired: false)
            );

        bool typeParametersChanged = false;

        if (node.TypeParameterList is not null)
        {
            typeParametersChanged =
                context.ReformatBoundaries(
                    [node.Identifier, node.TypeParameterList],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false)
                );
        }

        uint listIndentCount =
            node.TypeParameterList is { } typeParameters
            && context.IsLeading(typeParameters)
                ? indentCount + 1
                : GetIdentifierIndentCount(node, context, indentCount);

        bool parametersChanged =
            context.ReformatBoundaries(
                [
                    node.TypeParameterList?.AsSyntaxNodeOrToken()
                    ?? node.Identifier,
                    node.ParameterList
                ],
                BoundaryLayout.Structural(listIndentCount, breakRequired: false)
            );

        return identifierChanged
            || typeParametersChanged
            || parametersChanged;
    }

    private static bool ReformatNamePlacement(MethodDeclarationSyntax node, FormatContext context, uint indentCount) =>
        context.ReformatBoundaries(
            [
                node.ReturnType,
                node.ExplicitInterfaceSpecifier?.AsSyntaxNodeOrToken()
                ?? node.Identifier
            ],
            BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: true)
        );

    private static bool ReformatReturnTypePlacement(
        MethodDeclarationSyntax node,
        FormatContext context,
        uint indentCount
    ) =>
        node.Modifiers.Count > 0
        && context.ReformatBoundaries(
            [node.Modifiers.Last(), node.ReturnType],
            BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: true)
        );

    private static bool ReformatModifierPlacement(
        MethodDeclarationSyntax node,
        FormatContext context,
        int index,
        uint indentCount
    ) =>
        context.ReformatBoundaries(
            [node.Modifiers[index - 1], node.Modifiers[index]],
            BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: true)
        );

    private static bool ReformatBodyPlacement(
        MethodDeclarationSyntax node,
        FormatContext context,
        uint indentCount,
        bool newLineRequired
    ) =>
        context.ReformatBoundaries(
            [
                GetLastHeaderSyntaxNode(node).AsSyntaxNodeOrToken(),
                node.Body ?? throw new InvalidOperationException()
            ],
            BoundaryLayout.Structural(indentCount, newLineRequired)
        );

    private static bool FitsIntactClause(
        MethodDeclarationSyntax node,
        FormatContext context,
        ArrowExpressionClauseSyntax clause,
        uint indentCount
    )
    {
        long indentWidth = (long)indentCount * context.Options.IndentSize;

        SyntaxToken last =
            node.SemicolonToken.RawKind != 0
                ? node.SemicolonToken
                : clause.GetLastToken();

        return indentWidth < context.Options.MaxLineLength
            && (
                !context.WillBeMultiline(clause, includeWidth: false)
                    ? !context.IsSyntaxWidthExceeded(
                        clause.ArrowToken,
                        last,
                        (uint)(context.Options.MaxLineLength - indentWidth)
                    )
                    : !context.IsSyntaxWidthExceeded(
                        clause.ArrowToken,
                        last,
                        (uint)(context.Options.MaxLineLength - indentWidth)
                    )
            );
    }

    private static bool ReformatExpressionBodyPlacement(
        MethodDeclarationSyntax node,
        FormatContext context,
        uint indentCount,
        bool newLineRequired
    ) =>
        context.ReformatBoundaries(
            [
                GetLastHeaderSyntaxNode(node).AsSyntaxNodeOrToken(),
                node.ExpressionBody
                ?? throw new InvalidOperationException()
            ],
            BoundaryLayout.Structural(indentCount + 1, newLineRequired)
        );

    private static bool ReformatSemicolonBoundary(
        MethodDeclarationSyntax node,
        FormatContext context,
        uint indentCount
    ) =>
        context.ReformatBoundary(
            node.ExpressionBody?.GetLastToken()
            ?? GetLastHeaderSyntaxNode(node).GetLastToken(),
            node.SemicolonToken,
            BoundaryLayout.Structural(indentCount, breakRequired: false)
        );

    private static SyntaxNode GetLastHeaderSyntaxNode(MethodDeclarationSyntax node) =>
        (SyntaxNode?)node.ConstraintClauses.LastOrDefault()
        ?? node.ParameterList;

    protected override void NormalizeInlineSpacing(MethodDeclarationSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        MethodDeclarationSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when left.Is(node.ReturnType) => InlineSeparator.Space,
            _ when left.Is(node.Identifier) => InlineSeparator.None,
            _ when left.Is(node.ExpressionBody) => InlineSeparator.None,
            _ when left.Is(node.TypeParameterList) => InlineSeparator.None,

            _ when left.Is(node.ExplicitInterfaceSpecifier)
                => InlineSeparator.None,

            _ when right.Is(node.ExpressionBody) => InlineSeparator.Space,
            _ when right.Is(node.ReturnType) => InlineSeparator.Space,
            _ when right.Is(node.Body) => InlineSeparator.Space,
            _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
            _ when right.IsIn(node.ConstraintClauses) => InlineSeparator.Space,
            _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
            _ => null
        };

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        MethodDeclarationSyntax parent,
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

        if (child.IsKind(SyntaxKind.ParameterList)
            && parent.ExplicitInterfaceSpecifier is not null
        )
        {
            return (
                ChildBaselines.GetPrecedingDirectComponent(parent, child),
                0
            );
        }

        if (context.GetAttachedChildBaseline(parent, child) is { } attached)
        {
            return attached;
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

    protected override (SyntaxNode Left, SyntaxNode Right)? GetWidthPriorityPair(
        MethodDeclarationSyntax node,
        FormatContext context
    ) =>
        node.TypeParameterList is { } typeParameters
            ? (typeParameters, node.ParameterList)
            : null;
}
