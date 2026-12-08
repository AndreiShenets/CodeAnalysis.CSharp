using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats extension-owned header, constraint, body and member boundaries at the supplied baseline.</summary>
/// <example>At baseline 1, max_line_length = 40 and default indentation:
/// <code><![CDATA[
/// // Before:
///     extension<T>(T value) where T : class { }
/// // After:
///     extension<T>(T value)
///         where T : class
///     { }
/// ]]></code></example>
internal sealed class ExtensionBlockDeclarationFormatter : SyntaxFormatter<ExtensionBlockDeclarationSyntax>
{
    internal static ExtensionBlockDeclarationFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ExtensionBlockDeclarationSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        ExtensionBlockDeclarationSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Keyword) => InlineSeparator.None,
            _ when left.Is(node.TypeParameterList) => InlineSeparator.None,
            _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
            _ when left.Is(node.ParameterList) => InlineSeparator.Space,
            _ when left.IsIn(node.ConstraintClauses) => InlineSeparator.Space,
            _ when left.IsIn(node.Members) => InlineSeparator.Space,
            _ when left.Is(node.CloseBraceToken) => InlineSeparator.None,
            _ => null
        };

    protected override void Join(ExtensionBlockDeclarationSyntax node, FormatContext context)
    {
        _ = context.JoinListOpener(node.Keyword, node.TypeParameterList);

        _ = context.JoinListOpener(
            node.TypeParameterList?.GetLastToken()
            ?? node.Keyword,
            node.ParameterList
        );
    }

    protected override void ReformatLayout(ExtensionBlockDeclarationSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        ReformatStructure(node, context, indent);

        SyntaxNodeOrToken lastHeader = GetLastHeaderPart(node);

        if (node.OpenBraceToken.RawKind != 0
            && context.OnSameLine(lastHeader, node.OpenBraceToken)
            && context.IsMaxLineLengthExceeded(node.OpenBraceToken, node)
            && context.ReformatBoundary(
                lastHeader,
                node.OpenBraceToken,
                BoundaryLayout.Structural(indent, true)
            )
        )
        {
            ReformatStructure(node, context, indent);
        }

        if (context.ReformatConstraintSectionForWidth(node, node.ConstraintClauses, indent + 1))
        {
            ReformatStructure(node, context, indent);
        }
    }

    private static void ReformatStructure(ExtensionBlockDeclarationSyntax node, FormatContext context, uint indent)
    {
        List<SyntaxNodeOrToken> header = [node.Keyword];

        if (node.TypeParameterList is { } typeParameters)
        {
            header.Add(typeParameters);
        }

        if (node.ParameterList is { } parameters)
        {
            header.Add(parameters);
        }

        _ = context.ReformatBoundaries(
            header,
            BoundaryLayout.Structural(indent + 1, false)
        );

        _ = context.ReformatConstraintSection(
            node.ConstraintClauses,
            node.Keyword,
            GetHeaderBeforeSection(node),
            indent + 1
        );

        SyntaxNodeOrToken lastHeader = GetLastHeaderPart(node);

        if (node.OpenBraceToken.RawKind != 0)
        {
            bool multiline =
                context.SpansLines(node.Keyword, context.LastToken(lastHeader));

            TypeDeclarationLayout.ReformatBody(
                context,
                lastHeader,
                node.OpenBraceToken,
                node.CloseBraceToken,
                node.Members,
                indent,
                multiline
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
    }

    protected override (SyntaxNode Left, SyntaxNode Right)? GetWidthPriorityPair(
        ExtensionBlockDeclarationSyntax node,
        FormatContext context
    ) =>
        node.TypeParameterList is { } typeParameters
        && node.ParameterList is { } parameters
            ? (typeParameters, parameters)
            : null;

    private static SyntaxNodeOrToken GetHeaderBeforeSection(ExtensionBlockDeclarationSyntax node) =>
        node.ParameterList?.AsSyntaxNodeOrToken()
        ?? node.TypeParameterList?.AsSyntaxNodeOrToken()
        ?? node.Keyword;

    private static SyntaxNodeOrToken GetLastHeaderPart(ExtensionBlockDeclarationSyntax node) =>
        node.ConstraintClauses.Count > 0
            ? node.ConstraintClauses.Last()
            : GetHeaderBeforeSection(node);
}
