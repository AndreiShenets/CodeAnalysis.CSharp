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
}
