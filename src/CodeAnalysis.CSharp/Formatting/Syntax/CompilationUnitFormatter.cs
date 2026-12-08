using System.Collections.Generic;
using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Places every direct root entry at level zero, with minimum section/member gaps.</summary>
/// <example>With default options, root boundaries alone change:
/// <code>
/// // Before:
/// using System; class A { } class B { }
/// // After:
/// using System;
///
/// class A { }
///
/// class B { }
/// </code></example>
internal sealed class CompilationUnitFormatter : SyntaxFormatter<CompilationUnitSyntax>
{
    internal static CompilationUnitFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(CompilationUnitSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        CompilationUnitSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.IsIn(node.Externs) => InlineSeparator.Space,
            _ => null
        };

    protected override void ReformatLayout(CompilationUnitSyntax node, FormatContext context)
    {
        List<SyntaxNodeOrToken> parts = [default(SyntaxToken), .. node.ChildNodes()];

        _ = context.ReformatBoundaries(
            parts,
            BoundaryLayout.Grouped(indentCount: 0, breakRequired: true)
        );

        _ = context.ReformatSectionGaps(node.ChildNodes());

        SyntaxToken previous =
            node.ChildNodes()
                .LastOrDefault()
                ?.GetLastToken()
            ?? default;

        _ = context.ReformatBoundary(
            previous,
            node.EndOfFileToken,
            BoundaryLayout.FileEnd(indentCount: 0)
        );
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        CompilationUnitSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (parent, 0u);
}
