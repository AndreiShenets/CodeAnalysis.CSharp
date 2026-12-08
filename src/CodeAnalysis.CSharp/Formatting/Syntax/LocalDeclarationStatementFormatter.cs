using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats statement-owned prefix, declaration-start and terminator boundaries, then applies header width.</summary>
/// <example>At statement baseline 0 with max_line_length = 30:
/// <code>
/// // Before:
/// await using System.IO.Stream t = s;
/// // After ("System.IO.Stream t =" would still exceed 30 after a value split):
/// await using
///     System.IO.Stream t = s;
/// // Before and after (unchanged: compact boundaries preserve inline spacing):
/// const   int A = 1  ;
/// </code></example>
internal sealed class LocalDeclarationStatementFormatter : SyntaxFormatter<LocalDeclarationStatementSyntax>
{
    internal static LocalDeclarationStatementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(LocalDeclarationStatementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.Declaration) => InlineSeparator.None,
                    _ when left.Is(node.UsingKeyword) => InlineSeparator.Space,
                    _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                    _ when left.Is(node.AwaitKeyword) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(LocalDeclarationStatementSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        List<SyntaxNodeOrToken> parts = [];

        if (node.AwaitKeyword.IsKind(SyntaxKind.AwaitKeyword))
        {
            parts.Add(node.AwaitKeyword);
        }

        if (node.UsingKeyword.IsKind(SyntaxKind.UsingKeyword))
        {
            parts.Add(node.UsingKeyword);
        }

        foreach (SyntaxToken modifier in node.Modifiers)
        {
            parts.Add(modifier);
        }

        parts.Add(node.Declaration);

        _ = context.ReformatBoundaries(
            parts,
            BoundaryLayout.Structural(indent + 1, breakRequired: false)
        );

        _ = context.ReformatBoundary(
            node.Declaration,
            node.SemicolonToken,
            BoundaryLayout.Structural(indent, breakRequired: false)
        );

        if (parts.Count > 1
            && !context.FitsAfterDeclaratorSplits(node.Declaration, node, indent)
        )
        {
            _ = context.ReformatHeaderPartsForWidth(node, () => parts, indent);
        }
    }
}
