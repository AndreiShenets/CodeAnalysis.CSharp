using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class LocalDeclarationStatementSyntaxExtensions
{
    extension(LocalDeclarationStatementSyntax node)
    {
        /// <summary>
        /// Formats statement-owned prefix, declaration-start and terminator boundaries, then applies header width
        /// reductions from right to left: the whole declaration start, then the using keyword below await,
        /// remeasuring after each move and stopping when the header lines fit. The first header part never moves.
        /// When the declaration's own declarator chop or initializer split would make the line fit, nothing moves.
        /// The containing block or root owns the statement start; the variable declaration keeps its interior.
        /// </summary>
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
        internal (LocalDeclarationStatementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            (LocalDeclarationStatementSyntax result, bool changed) =
                node.ReformatStructure(options, indentCount, newLine, cancellationToken);

            // Declarator chopping and initializer splits belong to their own owners; when they suffice, header moves wait.
            if (result.GetHeaderParts().Count == 1
                || result.Declaration.FitsAfterDeclaratorSplits(result, options, indentCount, cancellationToken)
            )
            {
                return (result, changed);
            }

            (result, bool headerChanged) =
                result.ReformatHeaderPartsForWidth(
                    current => current.GetHeaderParts(),
                    current => current.ReformatStructure(options, indentCount, newLine, cancellationToken).Node,
                    indentCount,
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, changed || headerChanged);
        }

        /// <summary>
        /// Formats prefix and whole-declaration start boundaries at one flat continuation level and a standalone
        /// terminator at the statement baseline. Preserves authored code-line separation and inline spacing.
        /// </summary>
        /// <example>At statement baseline 2 with default options:
        /// <code>
        /// // Before:
        ///         await
        ///   using
        ///
        ///                 System.IO.Stream t = s
        ///                 ;
        /// // After:
        ///         await
        ///             using
        ///             System.IO.Stream t = s
        ///         ;
        /// </code></example>
        private (LocalDeclarationStatementSyntax Node, bool Changed) ReformatStructure(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (LocalDeclarationStatementSyntax result, bool headerChanged) =
                node.ReformatBoundaries(
                    node.GetHeaderParts(),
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

            return (result, headerChanged || terminatorChanged);
        }

        /// <summary>Returns the present prefix keywords and modifiers in source order, then the declaration.</summary>
        /// <example>
        /// <code>
        /// // Input: await using var t = s;  Result: [await, using, var t = s]
        /// // Input: const int A = 1;        Result: [const, int A = 1]
        /// // Input: int x;                  Result: [int x]
        /// </code></example>
        private IReadOnlyList<SyntaxNodeOrToken> GetHeaderParts()
        {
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

            return parts;
        }
    }

    extension(LocalDeclarationStatementSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this local declaration statement's own parts to the separators of Roslyn's
        /// default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// await  using  System.IO.Stream t = s ;
        /// // After:
        /// await using System.IO.Stream t = s;
        /// ]]></code></example>
        internal (LocalDeclarationStatementSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this local declaration statement's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Declaration) => InlineSeparator.None,
                _ when left.Is(node.UsingKeyword) => InlineSeparator.Space,
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when left.Is(node.AwaitKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}
