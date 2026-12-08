using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Normalizes the namespace's header boundaries and direct entry starts without indenting its contents.</summary>
/// <example>
/// With indentCount = 0 and default options:
/// <code>
/// // Before:
/// namespace Example; using System; struct S { }
/// // After:
/// namespace Example;
///
/// using System;
///
/// struct S { }
/// </code>
/// namespace Example; with no entries remains unchanged, including its final-newline presence.
/// </example>
internal sealed class FileScopedNamespaceDeclarationFormatter
    : SyntaxFormatter<FileScopedNamespaceDeclarationSyntax>
{
    internal static FileScopedNamespaceDeclarationFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(FileScopedNamespaceDeclarationSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        FileScopedNamespaceDeclarationSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.NamespaceKeyword) => InlineSeparator.Space,
            _ when left.Is(node.Name) => InlineSeparator.None,
            _ when left.IsIn(node.Externs) => InlineSeparator.Space,
            _ => null
        };

    protected override void ReformatLayout(FileScopedNamespaceDeclarationSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        _ = context.ReformatBoundary(
            node.NamespaceKeyword,
            node.Name,
            BoundaryLayout.Structural(indent + 1, false)
        );

        _ = context.ReformatBoundary(
            node.Name,
            node.SemicolonToken,
            BoundaryLayout.Structural(indent, false)
        );

        List<SyntaxNode> entries = [.. node.Externs, .. node.Usings, .. node.Members];
        List<SyntaxNodeOrToken> parts = [node.SemicolonToken, .. entries];

        _ = context.ReformatBoundaries(
            parts,
            BoundaryLayout.Grouped(indent, breakRequired: true)
        );

        _ = context.ReformatSectionGaps(entries, node.SemicolonToken);
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        FileScopedNamespaceDeclarationSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        (
            parent,
            child == parent.Name
            && context.IsLineLeading(child)
                ? 1u
                : 0u
        );
}
