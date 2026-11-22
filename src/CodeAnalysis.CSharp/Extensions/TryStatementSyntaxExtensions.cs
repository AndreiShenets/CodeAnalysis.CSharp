using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class TryStatementSyntaxExtensions
{
    extension(TryStatementSyntax node)
    {
        /// <summary>
        /// Places the try block and each immediate catch/finally clause at the statement baseline.
        /// Separates all of them when the statement is multiline, its <c>try</c> line exceeds the maximum
        /// width, or the try block has contents requiring expansion; a compact fitting statement stays inline.
        /// Removes blank lines at these boundaries; standalone comments use the statement baseline.
        /// </summary>
        /// <remarks>
        /// The containing owner places the statement start. Block, catch and finally interiors, including
        /// catch declarations, filters and clause-body placement, remain unchanged for their own owners.
        /// </remarks>
        /// <example>With statement level 2 and default options:
        /// <code>
        /// // Before:
        ///         try { }
        ///         catch { } finally { }
        /// // After (Changed = true):
        ///         try
        ///         { }
        ///         catch { }
        ///         finally { }
        /// </code>
        /// <c>try { } finally { }</c> that fits on its line is unchanged (<c>Changed = false</c>).
        /// </example>
        internal (TryStatementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            bool separate =
                node.HasMultilineSpan(cancellationToken)
                || node.Block.HasChildrenOrComments(cancellationToken)
                || node.IsMaxLineLengthExceeded(options, node.TryKeyword, cancellationToken);

            List<SyntaxNodeOrToken> components = [node.TryKeyword, node.Block];

            foreach (CatchClauseSyntax catchClause in node.Catches)
            {
                components.Add(catchClause);
            }

            if (node.Finally is not null)
            {
                components.Add(node.Finally);
            }

            return node.ReformatBoundaries(
                components,
                BoundaryLayout.Structural(indentCount, breakRequired: separate),
                options,
                newLine,
                cancellationToken
            );
        }
    }

    extension(TryStatementSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this try statement's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// try  { M(); }  catch (System.Exception) { }  finally { }
        /// // After:
        /// try { M(); } catch (System.Exception) { } finally { }
        /// ]]></code></example>
        internal (TryStatementSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this try statement's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.TryKeyword) => InlineSeparator.Space,
                _ when left.Is(node.Block) => InlineSeparator.Space,
                _ when left.IsIn(node.Catches) => InlineSeparator.Space,
                _ => null
            };
    }
}
