using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class NamespaceDeclarationSyntaxExtensions
{
    /// <summary>
    /// Places the namespace's name, braces, direct entries and optional terminator at explicit structural levels.
    /// Nonempty or multiline bodies and multiline headers place the opener below the header; compact empty bodies
    /// retain their shape. Shared boundaries preserve attachment, protected trivia, inline spacing and child interiors.
    /// Name interiors are delegated. There is no namespace width action or joining.
    /// </summary>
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
    internal static (NamespaceDeclarationSyntax Node, bool Changed) ReformatLayout(
        this NamespaceDeclarationSyntax node,
        FormattingOptions options,
        StructuralHonestyIndentationWalker indentationWalker,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    )
    {
        uint indentCount = indentationWalker.GetIndentCount(node);

        // Read on the registered node: the entries are spaced on detached snapshots the walker cannot query.
        bool[] entriesStayMultiline = GetEntries(node).StayMultiline(options, indentationWalker, cancellationToken);

        (NamespaceDeclarationSyntax result, bool changed) =
            node.ReformatBoundaries(
                [node.NamespaceKeyword, node.Name],
                BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                options,
                newLine,
                cancellationToken
            );

        bool hasEntries = result.Externs.Count + result.Usings.Count + result.Members.Count != 0;

        bool headerMultiline =
            TextSpan.FromBounds(result.NamespaceKeyword.SpanStart, result.Name.Span.End)
                .IsMultiline(result.SyntaxTree, cancellationToken);

        bool bodyMultiline =
            TextSpan.FromBounds(result.OpenBraceToken.SpanStart, result.CloseBraceToken.Span.End)
                .IsMultiline(result.SyntaxTree, cancellationToken);

        (result, bool openerChanged) =
            result.ReformatBoundaries(
                [result.Name, result.OpenBraceToken],
                BoundaryLayout.Structural(indentCount, hasEntries || headerMultiline || bodyMultiline),
                options,
                newLine,
                cancellationToken
            );

        bool entriesChanged = false;
        bool gapsChanged = false;

        if (hasEntries)
        {
            (result, bool firstChanged) =
                result.ReformatBoundaries(
                    [result.OpenBraceToken, GetEntries(result).First()],
                    BoundaryLayout.BlockStart(indentCount + 1),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, entriesChanged) =
                result.ReformatBoundaries(
                    GetEntries(result),
                    BoundaryLayout.Grouped(indentCount + 1, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

            entriesChanged |= firstChanged;

            (result, gapsChanged) =
                result.ReformatSectionGaps(GetEntries(result), entriesStayMultiline, newLine, cancellationToken);
        }

        SyntaxToken previous =
            hasEntries
                ? GetEntries(result).Last().GetLastToken()
                : result.OpenBraceToken;

        BoundaryLayout closingLayout =
            hasEntries
                ? BoundaryLayout.BlockEnd(indentCount, indentCount + 1)
                : BoundaryLayout.EmptyBlock(indentCount, indentCount + 1, breakRequired: bodyMultiline);

        (result, bool closerChanged) =
            result.ReformatBoundaries(
                [previous, result.CloseBraceToken],
                closingLayout,
                options,
                newLine,
                cancellationToken
            );

        bool terminatorChanged = false;

        if (result.SemicolonToken.RawKind != 0)
        {
            (result, terminatorChanged) =
                result.ReformatBoundaries(
                    [result.CloseBraceToken, result.SemicolonToken],
                    BoundaryLayout.Structural(indentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );
        }

        return (result, changed || openerChanged || entriesChanged || gapsChanged || closerChanged || terminatorChanged);
    }

    /// <summary>Returns only the direct body entries, in section order; the namespace name is excluded.</summary>
    /// <example>namespace N { using System; struct S { } } returns [using System;, struct S { }].</example>
    private static IEnumerable<SyntaxNode> GetEntries(NamespaceDeclarationSyntax node) =>
        node.Externs.Cast<SyntaxNode>().Concat(node.Usings).Concat(node.Members);

    extension(NamespaceDeclarationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this namespace declaration's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// namespace  N  {  using Alias = System.String;  struct S { }  }
        /// // After:
        /// namespace N { using Alias = System.String; struct S { } }
        /// ]]></code></example>
        internal (NamespaceDeclarationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this namespace declaration's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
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
    }
}
