using System;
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
/// Formats conversion-owned header, attribute, body-start and terminator boundaries, then moves header parts
/// right to left for width, one part per step: the type with its attached parameter list, <c>checked</c>,
/// <c>operator</c>, any explicit-interface specifier, <c>implicit</c>/<c>explicit</c>, and modifiers after
/// the first. A fitting prefix through a compact nonempty parameter opener leaves header placement unchanged
/// for the parameter owner's independent chopping. Child interiors remain opaque.
/// </summary>
/// <example>At declaration level 1 and max_line_length = 24 (the ruler marks column 24):
/// <code><![CDATA[
/// //                      ↓
/// // Before:
/// class C
/// {
///     public static implicit operator int(C value) => 0;
/// }
/// // After (arrow, then int(…), operator and implicit move):
/// class C
/// {
///     public static
///         implicit
///         operator
///         int(C value)
///         => 0;
/// }
/// ]]></code></example>
internal sealed class ConversionOperatorDeclarationFormatter
    : SyntaxFormatter<ConversionOperatorDeclarationSyntax>
{
    internal static ConversionOperatorDeclarationFormatter Instance { get; } = new();

    protected override void Join(ConversionOperatorDeclarationSyntax node, FormatContext context)
    {
        _ = context.JoinWhitespaceOnly(
            node.Type.GetLastToken(),
            node.ParameterList,
            InlineSeparator.None
        );
    }

    protected override void ReformatLayout(ConversionOperatorDeclarationSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);
        uint parameterListIndentCount = context.GetBaseline(node.ParameterList);

        // Read on the registered node, without a maximum width: a type whose only breaks its owners will join
        // keeps the header together, and width reductions stay with the header's own steps.
        bool typeStaysMultiline =
            context.WillBeMultiline(node.Type, includeWidth: false);

        HeaderPrediction prediction =
            context.PredictHeader(node, GetFirstHeaderToken(node));

        ReformatStructure(
            node,
            context,
            indentCount,
            typeStaysMultiline,
            prediction,
            parameterListIndentCount
        );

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

        if (context.ReformatHeaderPartsForWidth(node, () => GetHeaderParts(node), indentCount))
        {
            uint movedListIndentCount =
                context.GetMovedListIndentCount(
                    GetFirstHeaderToken(node),
                    node.ParameterList.OpenParenToken,
                    indentCount,
                    parameterListIndentCount
                );

            ReformatStructure(
                node,
                context,
                indentCount,
                typeStaysMultiline,
                prediction,
                movedListIndentCount
            );
        }
    }

    private static void ReformatStructure(
        ConversionOperatorDeclarationSyntax node,
        FormatContext context,
        uint indentCount,
        bool typeStaysMultiline,
        HeaderPrediction prediction,
        uint parameterListIndentCount
    )
    {
        _ = ReformatHeader(node, context, indentCount, typeStaysMultiline);

        if (node.Body is null)
        {
            _ = ReformatSemicolonBoundary(node, context, indentCount);
        }

        _ = context.ReformatAttributeSequence(node, indentCount);

        if (node.Body is { } body)
        {
            bool separate =
                prediction.HeaderPartStaysMultiline
                || context.HasBreakBetweenDirectParts(
                    node,
                    GetFirstHeaderToken(node),
                    body.GetLastToken()
                )
                || context.IsMaxLineLengthExceeded(body.GetFirstToken(), node);

            _ = context.ReformatBoundaries(
                [node.ParameterList, body],
                BoundaryLayout.Structural(indentCount, separate)
            );
        }
        else if (node.ExpressionBody is { } expressionBody)
        {
            // An already separated expression belongs to the clause's interior layout.
            // After a multiline signature, a compact clause continues the line where the parameter list starts.
            bool multilineSignature =
                prediction.SignatureStaysMultiline
                && context.HasMultilineSignature(node);

            bool separate =
                !context.WillBeMultiline(expressionBody, includeWidth: false)
                && (
                    multilineSignature
                    || context.IsMaxLineLengthExceeded(expressionBody.GetFirstToken(), node)
                );

            _ = context.ReformatBoundaries(
                [node.ParameterList, expressionBody],
                BoundaryLayout.Structural(
                    (
                        multilineSignature
                            ? parameterListIndentCount
                            : indentCount
                    )
                    + 1,
                    separate
                )
            );
        }

        _ = context.ReformatAttributeSequence(node, indentCount);
    }

    private static bool ReformatHeader(
        ConversionOperatorDeclarationSyntax node,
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

        List<SyntaxNodeOrToken> parts =
            [
                .. node.Modifiers,
                node.ImplicitOrExplicitKeyword,
                node.ExplicitInterfaceSpecifier?.AsSyntaxNodeOrToken()
                ?? node.OperatorKeyword
            ];

        // A specifier's following operator component uses the specifier baseline instead.
        if (node.ExplicitInterfaceSpecifier is null)
        {
            parts.AddRange(GetComponentTail(node));
        }

        bool boundariesChanged =
            context.ReformatBoundaries(
                parts,
                BoundaryLayout.Structural(indentCount + 1, breakRequired: false)
            );

        bool specifierChanged = false;

        if (node.ExplicitInterfaceSpecifier is not null)
        {
            specifierChanged =
                ReformatSpecifiedComponent(node, context, indentCount);
        }

        bool typeChanged = false;

        if (typeStaysMultiline
            && context.WillBeMultiline(node.Type, includeWidth: false)
        )
        {
            SyntaxToken preceding =
                node.CheckedKeyword.RawKind != 0
                    ? node.CheckedKeyword
                    : node.OperatorKeyword;

            typeChanged =
                context.ReformatBoundaries(
                    [preceding, node.Type],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: true)
                );
        }

        return headerStartChanged
            || boundariesChanged
            || specifierChanged
            || typeChanged;
    }

    private static bool ReformatSpecifiedComponent(
        ConversionOperatorDeclarationSyntax node,
        FormatContext context,
        uint indentCount
    )
    {
        ExplicitInterfaceSpecifierSyntax specifier =
            node.ExplicitInterfaceSpecifier
            ?? throw new InvalidOperationException();

        // The specifier's starting line is the conversion line or an ordinary continuation line.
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

        bool keywordChanged =
            context.ReformatBoundaries(
                [specifier, node.OperatorKeyword],
                BoundaryLayout.Structural(indentCount: specifierIndentCount + 1, breakRequired: false)
            );

        List<SyntaxNodeOrToken> componentParts = [node.OperatorKeyword, .. GetComponentTail(node)];

        bool componentChanged =
            context.ReformatBoundaries(
                componentParts,
                BoundaryLayout.Structural(indentCount + 1, breakRequired: false)
            );

        return keywordChanged || componentChanged;
    }

    private static SyntaxToken GetFirstHeaderToken(ConversionOperatorDeclarationSyntax node) =>
        node.Modifiers.Count > 0
            ? node.Modifiers[0]
            : node.ImplicitOrExplicitKeyword;

    private static List<SyntaxNodeOrToken> GetHeaderParts(ConversionOperatorDeclarationSyntax node)
    {
        List<SyntaxNodeOrToken> parts =
            [
                .. node.Modifiers,
                node.ImplicitOrExplicitKeyword
            ];

        if (node.ExplicitInterfaceSpecifier is { } specifier)
        {
            parts.Add(specifier);
        }

        parts.Add(node.OperatorKeyword);

        if (node.CheckedKeyword.RawKind != 0)
        {
            parts.Add(node.CheckedKeyword);
        }

        parts.Add(node.Type);

        return parts;
    }

    private static List<SyntaxNodeOrToken> GetComponentTail(ConversionOperatorDeclarationSyntax node)
    {
        List<SyntaxNodeOrToken> parts = [];

        if (node.CheckedKeyword.RawKind != 0)
        {
            parts.Add(node.CheckedKeyword);
        }

        parts.Add(node.Type);
        parts.Add(node.ParameterList);

        return parts;
    }

    private static bool ReformatSemicolonBoundary(
        ConversionOperatorDeclarationSyntax node,
        FormatContext context,
        uint indentCount
    ) =>
        context.ReformatBoundary(
            node.ExpressionBody?.GetLastToken()
            ?? node.ParameterList.GetLastToken(),
            node.SemicolonToken,
            BoundaryLayout.Structural(indentCount, breakRequired: false)
        );

    protected override void NormalizeInlineSpacing(ConversionOperatorDeclarationSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        ConversionOperatorDeclarationSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,

            _ when left.Is(node.ImplicitOrExplicitKeyword)
                => InlineSeparator.Space,

            _ when left.Is(node.OperatorKeyword) => InlineSeparator.Space,
            _ when left.Is(node.Type) => InlineSeparator.None,
            _ when left.Is(node.ExpressionBody) => InlineSeparator.None,
            _ when left.Is(node.CheckedKeyword) => InlineSeparator.Space,

            _ when left.Is(node.ExplicitInterfaceSpecifier)
                => InlineSeparator.None,

            _ when right.Is(node.ExpressionBody) => InlineSeparator.Space,
            _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
            _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when right.Is(node.Body) => InlineSeparator.Space,
            _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
            _ => null
        };

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ConversionOperatorDeclarationSyntax parent,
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

        if (parent.ExplicitInterfaceSpecifier is not null
            && !context.IsLineLeading(child)
            && (
                child == parent.CheckedKeyword
                || child == parent.Type
            )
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
}
