using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class FileScopedNamespaceDeclarationSyntaxExtensions
{
    /// <summary>
    /// Normalizes the namespace's header boundaries and direct entry starts without indenting its contents.
    /// Requires a blank line after the header only when entries exist, then applies common section/member spacing.
    /// Preserves larger gaps, inline spacing, authored header breaks, name/entry interiors and exterior trivia.
    /// No width action, joining or final-newline insertion is selected.
    /// </summary>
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
    internal static (FileScopedNamespaceDeclarationSyntax Node, bool Changed) ReformatLayout(
        this FileScopedNamespaceDeclarationSyntax node,
        FormattingOptions options,
        StructuralHonestyIndentationWalker indentationWalker,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    )
    {
        uint indentCount = indentationWalker.GetIndentCount(node);

        // Read on the registered node: the entries are spaced on detached snapshots the walker cannot query.
        bool[] entriesStayMultiline = GetEntries(node).StayMultiline(options, indentationWalker, cancellationToken);

        (FileScopedNamespaceDeclarationSyntax result, bool changed) =
            node.ReformatBoundaries(
                [node.NamespaceKeyword, node.Name],
                BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                options,
                newLine,
                cancellationToken
            );

        (result, bool terminatorChanged) =
            result.ReformatBoundaries(
                [result.Name, result.SemicolonToken],
                BoundaryLayout.Structural(indentCount, breakRequired: false),
                options,
                newLine,
                cancellationToken
            );

        List<SyntaxNodeOrToken> parts = [result.SemicolonToken, .. GetEntries(result)];

        (result, bool entriesChanged) =
            result.ReformatBoundaries(
                parts,
                BoundaryLayout.Grouped(indentCount, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );

        (result, bool gapsChanged) =
            result.ReformatSectionGaps(GetEntries(result), entriesStayMultiline, newLine, cancellationToken, result.SemicolonToken);

        return (result, changed || terminatorChanged || entriesChanged || gapsChanged);
    }

    /// <summary>Returns only the direct namespace entries, excluding its name and header tokens.</summary>
    /// <example>namespace N; using System; class C { } returns [using System;, class C { }].</example>
    private static IEnumerable<SyntaxNode> GetEntries(FileScopedNamespaceDeclarationSyntax node) =>
        node.Externs.Cast<SyntaxNode>().Concat(node.Usings).Concat(node.Members);

    extension(FileScopedNamespaceDeclarationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this file scoped namespace declaration's own parts to the separators of
        /// Roslyn's default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own
        /// owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// namespace  Example ;
        /// // After:
        /// namespace Example;
        /// ]]></code></example>
        internal (FileScopedNamespaceDeclarationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this file scoped namespace declaration's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.NamespaceKeyword) => InlineSeparator.Space,
                _ when left.Is(node.Name) => InlineSeparator.None,
                _ when left.IsIn(node.Externs) => InlineSeparator.Space,
                _ => null
            };
    }
}
