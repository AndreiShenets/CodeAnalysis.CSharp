using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class GotoStatementSyntaxExtensions
{
    extension(GotoStatementSyntax node)
    {
        /// <summary>
        /// Joins a whitespace-only break before <c>;</c> with no space, places separated target parts (<c>case</c>,
        /// <c>default</c>, the label or case value) at the statement baseline + 1 and a protected standalone <c>;</c>
        /// at the statement baseline, removing structural gaps. Authored separation stays. Applies to <c>goto
        /// label;</c>, <c>goto case 1;</c> and <c>goto default;</c>. The containing owner places the statement; the
        /// case value keeps its interior.
        /// </summary>
        /// <example>At statement baseline 3 with default options:
        /// <code>
        /// // Before:
        ///             goto
        ///
        ///                     case 2
        ///                 ;
        /// // After (Changed = true):
        ///             goto
        ///                 case 2;
        /// // Before and after (unchanged: the comment protects the terminator):
        ///             goto end // keep
        ///             ;
        /// </code></example>
        internal (GotoStatementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);
            (GotoStatementSyntax result, bool joined) = node.JoinTerminator(cancellationToken);
            List<SyntaxNodeOrToken> parts = [result.GotoKeyword];

            if (result.CaseOrDefaultKeyword.RawKind != 0)
            {
                parts.Add(result.CaseOrDefaultKeyword);
            }

            if (result.Expression is { } expression)
            {
                parts.Add(expression);
            }

            (result, bool targetChanged) =
                result.ReformatBoundaries(
                    parts,
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            SyntaxNodeOrToken last = result.SemicolonToken.GetPreviousToken();

            (result, bool terminatorChanged) =
                result.ReformatBoundaries(
                    [last, result.SemicolonToken],
                    BoundaryLayout.Structural(indentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, joined || targetChanged || terminatorChanged);
        }
    }

    extension(GotoStatementSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this goto statement's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// goto  case   2 ;
        /// // After:
        /// goto case 2;
        /// ]]></code></example>
        internal (GotoStatementSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this goto statement's direct parts; <see langword="null"/>
        /// keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
                _ when left.IsIn(node.AttributeLists) => InlineSeparator.Space,
                _ when left.Is(node.GotoKeyword) => InlineSeparator.Space,
                _ when left.Is(node.CaseOrDefaultKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}
