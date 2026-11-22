using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ForEachStatementSyntaxExtensions
{
    extension(ForEachStatementSyntax node)
    {
        /// <summary>
        /// Places the foreach statement's keywords, parentheses, header sections and body using the shared foreach
        /// layout. The iteration variable is its type and name: a whitespace-only break between them joins with one
        /// space, and a name guarded by protective trivia continues its type one level in.
        /// </summary>
        /// <example>With statement level 2 and default options:
        /// <code>
        /// // Before:
        ///         foreach (int
        ///             item in values) continue;
        /// // After (Changed = true):
        ///         foreach (
        ///             int item
        ///             in values
        ///         )
        ///             continue;
        /// </code>
        /// </example>
        internal (ForEachStatementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatForEachLayout(
                current => [current.Type, current.Identifier],
                options,
                indentationWalker,
                newLine,
                cancellationToken
            );
    }

    extension(ForEachStatementSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this for each statement's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// await  foreach  ( var  row  in  rows )  { }
        /// // After:
        /// await foreach (var row in rows) { }
        /// ]]></code></example>
        internal (ForEachStatementSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this for each statement's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.ForEachKeyword) => InlineSeparator.Space,
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ when left.Is(node.Type) => InlineSeparator.Space,
                _ when left.Is(node.Identifier) => InlineSeparator.Space,
                _ when left.Is(node.InKeyword) => InlineSeparator.Space,
                _ when left.Is(node.Expression) => InlineSeparator.None,
                _ when left.Is(node.CloseParenToken) => InlineSeparator.Space,
                _ when left.Is(node.AwaitKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}
