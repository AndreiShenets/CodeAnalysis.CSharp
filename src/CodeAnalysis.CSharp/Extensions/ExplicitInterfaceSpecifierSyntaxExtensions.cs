using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ExplicitInterfaceSpecifierSyntaxExtensions
{
    extension(ExplicitInterfaceSpecifierSyntax node)
    {
        /// <summary>
        /// Normalizes only the name/terminal-dot boundary at one level beyond the specifier's supplied
        /// starting-line baseline. Preserves inline spacing and authored separation; comments may require
        /// a break. Neither width nor multiline name content introduces a dot break. The name's interior,
        /// the specifier's exterior start and its following host token remain unchanged.
        /// </summary>
        /// <example>At specifier baseline 2 with default options:
        /// <code><![CDATA[
        /// // Before:
        /// class C : System.IDisposable
        /// {
        ///     void
        ///         System.IDisposable
        ///
        /// .Dispose()
        ///     { }
        /// }
        /// // After:
        /// class C : System.IDisposable
        /// {
        ///     void
        ///         System.IDisposable
        ///             .Dispose()
        ///     { }
        /// }
        /// // Inline System.IDisposable.Dispose() is unchanged, even when overlong.
        /// ]]></code></example>
        internal (ExplicitInterfaceSpecifierSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [node.Name, node.DotToken],
                BoundaryLayout.Structural(indentationWalker.GetIndentCount(node) + 1, breakRequired: false),
                options,
                newLine,
                cancellationToken
            );
    }

    extension(ExplicitInterfaceSpecifierSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this explicit interface specifier's own parts to the separators of Roslyn's
        /// default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// I .
        /// // After:
        /// I.
        /// ]]></code></example>
        internal (ExplicitInterfaceSpecifierSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this explicit interface specifier's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Name) => InlineSeparator.None,
                _ => null
            };
    }
}
