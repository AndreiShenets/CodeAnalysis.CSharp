using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Normalizes directive-owned header, alias-target and semicolon boundaries at the supplied start level.</summary>
/// <example>With indentCount = 0 and default options:
/// <code>
/// // Before:
/// using
/// Text =
/// System.String
///     ;
/// // After:
/// using
///     Text =
///         System.String;
/// // Before (a comment protects the semicolon):
/// using System // import
/// ;
/// // After (unchanged):
/// using System // import
/// ;
/// </code></example>
internal sealed class UsingDirectiveFormatter : SyntaxFormatter<UsingDirectiveSyntax>
{
    internal static UsingDirectiveFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(UsingDirectiveSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        UsingDirectiveSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.UsingKeyword) => InlineSeparator.Space,
            _ when left.Is(node.Name) => InlineSeparator.None,
            _ when left.Is(node.Alias) => InlineSeparator.Space,
            _ when left.Is(node.GlobalKeyword) => InlineSeparator.Space,
            _ when left.Is(node.NamespaceOrType) => InlineSeparator.None,
            _ when left.Is(node.StaticKeyword) => InlineSeparator.Space,
            _ when left.Is(node.UnsafeKeyword) => InlineSeparator.Space,
            _ => null
        };

    protected override void Join(UsingDirectiveSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.NamespaceOrType, node.SemicolonToken, InlineSeparator.None);

    protected override void ReformatLayout(UsingDirectiveSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        bool aliasMultiline =
            node.Alias is { } name
            && context.WillBeMultiline(name, includeWidth: false);

        List<SyntaxNodeOrToken> header = [];

        foreach (
            SyntaxToken keyword
            in new[]
            {
                node.GlobalKeyword,
                node.UsingKeyword,
                node.StaticKeyword,
                node.UnsafeKeyword
            }
        )
        {
            if (keyword.RawKind != 0)
            {
                header.Add(keyword);
            }
        }

        header.Add((SyntaxNode?)node.Alias ?? node.NamespaceOrType);

        _ = context.ReformatBoundaries(
            header,
            BoundaryLayout.Structural(indent + 1, false)
        );

        if (node.Alias is { } alias)
        {
            uint targetIndent =
                indent
                + (
                    context.OnSameLine(node.GetFirstToken(), alias)
                        ? 1u
                        : 2u
                )
                + (aliasMultiline ? 1u : 0u);

            _ = context.ReformatBoundary(
                alias,
                node.NamespaceOrType,
                BoundaryLayout.Structural(targetIndent, false)
            );

            _ = context.ReformatBoundary(
                node.NamespaceOrType,
                node.SemicolonToken,
                BoundaryLayout.Structural(indent, false)
            );

            SyntaxToken start = node.NamespaceOrType.GetFirstToken();

            if (!aliasMultiline
                && context.OnSameLine(alias, node.NamespaceOrType)
                && context.IsMaxLineLengthExceeded(start, node)
            )
            {
                _ = context.ReformatBoundary(
                    alias,
                    node.NamespaceOrType,
                    BoundaryLayout.Structural(targetIndent, true)
                );
            }

            return;
        }

        _ = context.ReformatBoundary(
            node.NamespaceOrType,
            node.SemicolonToken,
            BoundaryLayout.Structural(indent, false)
        );
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        UsingDirectiveSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        parent.Alias is { } alias
        && child == parent.NamespaceOrType
        && context.IsLineLeading(child)
            ? (alias, context.IsLineLeading(alias.EqualsToken) ? 2u : 1u)
            : context.GetDefaultChildBaseline(parent, child);
}
