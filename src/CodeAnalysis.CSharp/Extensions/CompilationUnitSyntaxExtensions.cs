using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class CompilationUnitSyntaxExtensions
{
    /// <summary>
    /// Places every direct root entry at level zero, with minimum section/member gaps.
    /// Preserves larger gaps and child interiors; standalone EOF comments use the root baseline.
    /// </summary>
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
    internal static (CompilationUnitSyntax Node, bool Changed) ReformatLayout(
        this CompilationUnitSyntax node,
        FormattingOptions options,
        StructuralHonestyIndentationWalker indentationWalker,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    )
    {
        // Read on the registered node: the entries are spaced on detached snapshots the walker cannot query.
        bool[] entriesStayMultiline = node.ChildNodes().StayMultiline(options, indentationWalker, cancellationToken);

        // A missing preceding token represents the file edge, retaining its authored leading gaps.
        List<SyntaxNodeOrToken> parts = [default(SyntaxToken)];
        foreach (SyntaxNode entry in node.ChildNodes())
        {
            parts.Add(entry);
        }

        (CompilationUnitSyntax result, bool changed) =
            node.ReformatBoundaries(
                parts,
                BoundaryLayout.Grouped(indentCount: 0, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );

        (CompilationUnitSyntax spaced, bool gapsChanged) =
            result.ReformatSectionGaps(result.ChildNodes(), entriesStayMultiline, newLine, cancellationToken);

        SyntaxToken previous = spaced.ChildNodes().LastOrDefault()?.GetLastToken() ?? default(SyntaxToken);

        (CompilationUnitSyntax formatted, bool eofChanged) =
            spaced.ReformatBoundaries(
                [previous, spaced.EndOfFileToken],
                BoundaryLayout.FileEnd(indentCount: 0),
                options,
                newLine,
                cancellationToken
            );

        return (formatted, changed || gapsChanged || eofChanged);
    }

    extension(CompilationUnitSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this compilation unit's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        internal (CompilationUnitSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this compilation unit's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.IsIn(node.Externs) => InlineSeparator.Space,
                _ => null
            };
    }
}
