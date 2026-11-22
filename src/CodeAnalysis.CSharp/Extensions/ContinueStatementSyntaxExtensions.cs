using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ContinueStatementSyntaxExtensions
{
    extension(ContinueStatementSyntax node)
    {
        /// <summary>
        /// Joins a whitespace-only break before <c>;</c> with no space, places a separated label name at the statement
        /// baseline + 1 and a protected standalone <c>;</c> at the statement baseline, removing structural gaps.
        /// Authored keyword/name separation stays. The containing owner places the statement.
        /// </summary>
        /// <example>At statement baseline 2 with default options:
        /// <code>
        /// // Before:
        ///         continue
        ///                 outer
        ///             ;
        /// // After (Changed = true):
        ///         continue
        ///             outer;
        /// // Before and after (unchanged: the comment protects the terminator):
        ///         continue // keep
        ///         ;
        /// </code></example>
        internal (ContinueStatementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatJumpStatement(
                static current => current.ContinueKeyword,
#pragma warning disable RSEXPERIMENTAL006 // A labeled break or continue name is a preview API in Roslyn 5.9.
                static current => current.Name,
#pragma warning restore RSEXPERIMENTAL006
                static current => current.SemicolonToken,
                indentationWalker.GetIndentCount(node),
                options,
                newLine,
                cancellationToken
            );
    }

    extension(ContinueStatementSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this continue statement's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// continue  outer ;
        /// // After:
        /// continue outer;
        /// ]]></code></example>
        internal (ContinueStatementSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this continue statement's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
                _ when left.IsIn(node.AttributeLists) => InlineSeparator.Space,
                _ when left.Is(node.ContinueKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}
