using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class FieldDeclarationSyntaxExtensions
{
    extension(FieldDeclarationSyntax node)
    {
        /// <summary>
        /// Formats modifier and whole-declaration start boundaries at one flat continuation level,
        /// standalone terminators at the field baseline, and exterior attribute-sequence placement.
        /// Preserves authored code-line separation and inline spacing. The containing type owns the
        /// first field start; attribute lists and variable declarations retain their interior formatting.
        /// Width reduction is limited to the shared attribute-exterior operation.
        /// </summary>
        /// <example>At field baseline 1 with default options:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     [System.Obsolete] public
        ///
        /// static
        /// int Value
        ///         ;
        /// }
        /// // After:
        /// class C
        /// {
        ///     [System.Obsolete]
        ///     public
        ///         static
        ///         int Value
        ///     ;
        /// }
        /// // Before and after (unchanged: compact boundaries preserve inline spacing):
        /// class C
        /// {
        ///     [System.Obsolete] public   int Value  ;
        /// }
        /// </code></example>
        internal (FieldDeclarationSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (FieldDeclarationSyntax result, bool headerChanged) =
                node.ReformatBoundaries(
                    [.. node.Modifiers, node.Declaration],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool terminatorChanged) =
                result.ReformatBoundaries(
                    [result.Declaration, result.SemicolonToken],
                    BoundaryLayout.Structural(indentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool attributesChanged) =
                result.ReformatAttributeSequence(options, indentCount, newLine, cancellationToken);

            return (result, headerChanged || terminatorChanged || attributesChanged);
        }
    }
}
