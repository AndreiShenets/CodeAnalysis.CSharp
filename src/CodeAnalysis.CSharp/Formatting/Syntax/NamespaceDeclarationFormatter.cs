using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Places the namespace's name, braces, direct entries and optional terminator at explicit structural levels.</summary>
/// <example>
/// With indentCount = 0 and default options:
/// <code>
/// // Before:
/// namespace Example { using System; struct S { } }
/// // After:
/// namespace Example
/// {
///     using System;
///
///     struct S { }
/// }
/// </code>
/// namespace Example { /* note */ } stays unchanged regardless of width.
/// </example>
internal sealed class NamespaceDeclarationFormatter : SyntaxFormatter<NamespaceDeclarationSyntax>
{
    internal static NamespaceDeclarationFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(NamespaceDeclarationSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        NamespaceDeclarationSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.NamespaceKeyword) => InlineSeparator.Space,
            _ when left.Is(node.Name) => InlineSeparator.Space,
            _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
            _ when left.IsIn(node.Usings) => InlineSeparator.Space,
            _ when left.IsIn(node.Members) => InlineSeparator.Space,
            _ when left.IsIn(node.Externs) => InlineSeparator.Space,
            _ when left.Is(node.CloseBraceToken) => InlineSeparator.None,
            _ => null
        };

    protected override void ReformatLayout(NamespaceDeclarationSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        _ = context.ReformatBoundary(
            node.NamespaceKeyword,
            node.Name,
            BoundaryLayout.Structural(indent + 1, false)
        );

        List<SyntaxNode> entries = [.. node.Externs, .. node.Usings, .. node.Members];
        bool hasEntries = entries.Count != 0;
        bool headerMultiline = context.SpansLines(node.NamespaceKeyword, node.Name.GetLastToken());
        bool bodyMultiline = context.SpansLines(node.OpenBraceToken, node.CloseBraceToken);

        _ = context.ReformatBoundary(
            node.Name,
            node.OpenBraceToken,
            BoundaryLayout.Structural(
                indent,
                hasEntries || headerMultiline || bodyMultiline
            )
        );

        SyntaxToken previous = node.OpenBraceToken;

        if (hasEntries)
        {
            _ = context.ReformatBoundary(
                previous,
                entries[0],
                BoundaryLayout.BlockStart(indent + 1)
            );

            _ = context.ReformatBoundaries(
                entries,
                BoundaryLayout.Grouped(indent + 1, breakRequired: true)
            );

            _ = context.ReformatSectionGaps(entries);
            previous = entries[entries.Count - 1].GetLastToken();
        }

        BoundaryLayout closingLayout =
            hasEntries
                ? BoundaryLayout.BlockEnd(indent, indent + 1)
                : BoundaryLayout.EmptyBlock(indent, indent + 1, breakRequired: bodyMultiline);

        _ = context.ReformatBoundary(previous, node.CloseBraceToken, closingLayout);

        if (node.SemicolonToken.RawKind != 0)
        {
            _ = context.ReformatBoundary(
                node.CloseBraceToken,
                node.SemicolonToken,
                BoundaryLayout.Structural(indent, false)
            );
        }
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        NamespaceDeclarationSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() switch
        {
            SyntaxKind.OpenBraceToken
            or SyntaxKind.CloseBraceToken
            or SyntaxKind.SemicolonToken
                => (parent, 0u),

            _ when child == parent.Name
                => (parent, context.IsLineLeading(child) ? 1u : 0u),

            _ => (parent, 1u)
        };
}
