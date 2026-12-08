using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats delegate-owned header, attribute, constraint-start and semicolon boundaries at the supplied baseline.</summary>
/// <example>With default options at declaration baseline 0:
/// <code><![CDATA[
/// // Before:
/// delegate void D<T>
/// (T value)
/// where T : class;
/// // After:
/// delegate void D<T>(T value)
///     where T : class;
/// ]]></code></example>
internal sealed class DelegateDeclarationFormatter : SyntaxFormatter<DelegateDeclarationSyntax>
{
    internal static DelegateDeclarationFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(DelegateDeclarationSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        DelegateDeclarationSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.DelegateKeyword) => InlineSeparator.Space,
            _ when left.Is(node.ReturnType) => InlineSeparator.Space,
            _ when left.Is(node.Identifier) => InlineSeparator.None,
            _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when left.Is(node.TypeParameterList) => InlineSeparator.None,
            _ when right.Is(node.DelegateKeyword) => InlineSeparator.Space,
            _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
            _ when right.IsIn(node.ConstraintClauses) => InlineSeparator.Space,
            _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
            _ => null
        };

    protected override void Join(DelegateDeclarationSyntax node, FormatContext context)
    {
        _ = context.JoinListOpener(node.Identifier, node.TypeParameterList);

        _ = context.JoinListOpener(
            node.TypeParameterList?.GetLastToken()
            ?? node.Identifier,
            node.ParameterList
        );
    }

    protected override void ReformatLayout(DelegateDeclarationSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        bool typeStaysMultiline = context.WillBeMultiline(node.ReturnType, includeWidth: false);
        ReformatStructure(node, context, indent, typeStaysMultiline);

        if (
            context.ReformatConstraintSectionForWidth(
                node,
                node.ConstraintClauses,
                GetSectionIndent(node, context, indent)
            )
        )
        {
            ReformatStructure(node, context, indent, typeStaysMultiline);
        }

        ReformatHeaderForWidth(node, context, indent);
    }

    private static void ReformatHeaderForWidth(DelegateDeclarationSyntax node, FormatContext context, uint indent)
    {
        if (
            context.FitsAfterParameterChopping(
                node.ParameterList,
                node,
                context.GetFirstHeaderToken(node),
                indent
            )
        )
        {
            return;
        }

        bool identifierChanged =
            context.OnSameLine(node.ReturnType, node.Identifier)
            && context.IsMaxLineLengthExceeded(node.Identifier, node)
            && !context.FollowsNarrowLeftPart(node.Identifier)
            && context.ReformatBoundary(
                node.ReturnType,
                node.Identifier,
                BoundaryLayout.Structural(indent + 1, true)
            );

        SyntaxToken typeStart = node.ReturnType.GetFirstToken();

        bool typeChanged =
            context.OnSameLine(node.DelegateKeyword, typeStart)
            && context.IsMaxLineLengthExceeded(typeStart, node)
            && context.ReformatBoundary(
                node.DelegateKeyword,
                node.ReturnType,
                BoundaryLayout.Structural(indent + 1, true)
            );

        bool multiline = context.WillBeMultiline(node.ReturnType, includeWidth: false);

        if (identifierChanged || typeChanged)
        {
            ReformatStructure(node, context, indent, multiline);
        }

        bool typeSeparated = !context.OnSameLine(node.DelegateKeyword, typeStart);

        for (int index = node.Modifiers.Count; typeSeparated && index > 0; index--)
        {
            SyntaxToken part =
                index == node.Modifiers.Count
                    ? node.DelegateKeyword
                    : node.Modifiers[index];

            SyntaxToken previous = node.Modifiers[index - 1];

            if (context.OnSameLine(previous, part)
                && context.IsMaxLineLengthExceeded(part, node)
                && !context.FollowsNarrowLeftPart(part)
            )
            {
                _ = context.ReformatBoundary(
                    previous,
                    part,
                    BoundaryLayout.Structural(indent + 1, true)
                );

                ReformatStructure(node, context, indent, multiline);
            }
        }
    }

    private static void ReformatStructure(
        DelegateDeclarationSyntax node,
        FormatContext context,
        uint indent,
        bool typeStaysMultiline
    )
    {
        List<SyntaxNodeOrToken> parts =
            [
                .. node.Modifiers,
                node.DelegateKeyword,
                node.ReturnType,
                node.Identifier
            ];

        if (node.TypeParameterList is { } typeParameters)
        {
            parts.Add(typeParameters);
        }

        parts.Add(node.ParameterList);

        _ = context.ReformatBoundaries(
            parts,
            BoundaryLayout.Structural(indent + 1, false)
        );

        if (typeStaysMultiline)
        {
            _ = context.ReformatBoundaries(
                [
                    node.DelegateKeyword,
                    node.ReturnType,
                    node.Identifier
                ],
                BoundaryLayout.Structural(indent + 1, true)
            );
        }

        SyntaxToken first = context.GetFirstHeaderToken(node);

        _ = context.ReformatConstraintSection(
            node.ConstraintClauses,
            first,
            node.ParameterList,
            GetSectionIndent(node, context, indent)
        );

        SyntaxNodeOrToken lastHeader =
            node.ConstraintClauses.Count > 0
                ? node.ConstraintClauses.Last()
                : node.ParameterList;

        _ = context.ReformatBoundary(
            lastHeader,
            node.SemicolonToken,
            BoundaryLayout.Structural(indent, false)
        );

        if (node.AttributeLists.Count > 0)
        {
            bool multiline =
                context.SpansLines(first, node.GetLastToken());

            _ = context.ReformatAttributeSequence(node, indent, multiline);
        }
    }

    private static uint GetSectionIndent(DelegateDeclarationSyntax node, FormatContext context, uint indent) =>
        indent
        + (
            context.OnSameLine(
                context.GetFirstHeaderToken(node),
                node.Identifier
            )
                ? 1u
                : 2u
        );

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        DelegateDeclarationSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    )
    {
        if (context.GetAttachedChildBaseline(parent, child) is { } attached)
        {
            return attached;
        }

        if (!child.IsKind(SyntaxKind.ArrowExpressionClause))
        {
            bool connected =
                context.OnSameLine(
                    context.GetFirstHeaderToken(parent),
                    context.FirstToken(child)
                );

            return (parent, connected ? 0u : 1u);
        }

        return context.GetDefaultChildBaseline(parent, child);
    }

    protected override (SyntaxNode Left, SyntaxNode Right)? GetWidthPriorityPair(
        DelegateDeclarationSyntax node,
        FormatContext context
    ) =>
        node.TypeParameterList is { } typeParameters
            ? (typeParameters, node.ParameterList)
            : null;
}
