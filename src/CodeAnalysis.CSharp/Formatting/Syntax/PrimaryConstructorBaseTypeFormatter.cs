using System.Collections.Generic;
using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Joins a whitespace-separated type/argument opener without a space; otherwise normalizes.</summary>
/// <example><code><![CDATA[
/// // Before:
/// B ()
/// // After:
/// B()
/// ]]></code></example>
internal sealed class PrimaryConstructorBaseTypeFormatter : SyntaxFormatter<PrimaryConstructorBaseTypeSyntax>
{
    internal static PrimaryConstructorBaseTypeFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(PrimaryConstructorBaseTypeSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    private static InlineSeparator? InlineSeparatorFor(PrimaryConstructorBaseTypeSyntax node, SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
        (left, right) switch
        {
            _ when left.Is(node.Type) => InlineSeparator.None,
            _ => null
        };

    protected override void Join(PrimaryConstructorBaseTypeSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.Type, node.ArgumentList, InlineSeparator.None);

    protected override void ReformatLayout(PrimaryConstructorBaseTypeSyntax node, FormatContext context) =>
        _ = context.ReformatBoundary(
            node.Type,
            node.ArgumentList,
            BoundaryLayout.Structural(context.GetBaseline(node) + 1, false)
        );

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        PrimaryConstructorBaseTypeSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child == parent.ArgumentList && !context.IsLineLeading(child)
            ? (parent.Type, 0u)
            : context.GetDefaultChildBaseline(parent, child);

    protected override (SyntaxNode Left, SyntaxNode Right)? GetWidthPriorityPair(
        PrimaryConstructorBaseTypeSyntax node,
        FormatContext context
    ) =>
        (node.Type, node.ArgumentList);
}
