using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ForEachVariableStatementSyntaxExtensions
{
    extension(ForEachVariableStatementSyntax node)
    {
        /// <summary>
        /// Places the deconstruction foreach statement's keywords, parentheses, header sections and body using the
        /// shared foreach layout. The iteration variable is one part: only its start is placed, and its
        /// deconstruction interior remains unchanged.
        /// </summary>
        /// <example>With statement level 2 and default options:
        /// <code>
        /// // Before:
        ///         foreach (var (key, value)
        ///             in pairs) continue;
        /// // After (Changed = true):
        ///         foreach (
        ///             var (key, value)
        ///             in pairs
        ///         )
        ///             continue;
        /// </code>
        /// </example>
        internal (ForEachVariableStatementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatForEachLayout(
                current => [current.Variable],
                options,
                indentationWalker,
                newLine,
                cancellationToken
            );
    }

    extension(ForEachVariableStatementSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this for each variable statement's own parts to the separators of Roslyn's
        /// default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// await  foreach  ( (var id, var name)  in  rows )  { }
        /// // After:
        /// await foreach ((var id, var name) in rows) { }
        /// ]]></code></example>
        internal (ForEachVariableStatementSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this for each variable statement's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.ForEachKeyword) => InlineSeparator.Space,
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ when left.Is(node.Variable) => InlineSeparator.Space,
                _ when left.Is(node.InKeyword) => InlineSeparator.Space,
                _ when left.Is(node.Expression) => InlineSeparator.None,
                _ when left.Is(node.CloseParenToken) => InlineSeparator.Space,
                _ when left.Is(node.AwaitKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}
