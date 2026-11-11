using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ArgumentSyntaxExtensions
{
    extension(ArgumentSyntax node)
    {
        /// <summary>
        /// Formats the boundaries between an argument's name colon, ref-kind keyword and expression. Authored breaks
        /// are kept, with each separated part flat at the argument baseline + 1 and gaps removed; nothing joins.
        /// A name colon directly followed by code gets one space; other inline spacing is preserved. The parent
        /// places the argument; the name and expression interiors stay with their owners.
        /// </summary>
        /// <example>At argument level 3:
        /// <code><![CDATA[
        /// // Before:
        ///             result:
        ///             out
        ///
        ///                 result
        /// // After:
        ///             result:
        ///                 out
        ///                 result
        /// // Before:
        ///             value:value
        /// // After:
        ///             value: value
        /// ]]></code></example>
        internal (ArgumentSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.ContainsDiagnostics || (node.NameColon is null && node.RefKindKeyword.RawKind == 0))
            {
                return (node, false);
            }

            ArgumentSyntax result = node;
            bool spaced = false;

            if (result.NameColon is { } nameColon
                && !nameColon.ColonToken.HasTrailingTrivia
                && !nameColon.ColonToken.GetNextToken().HasLeadingTrivia
            )
            {
                result =
                    result.ReplaceToken(
                        nameColon.ColonToken,
                        nameColon.ColonToken.WithTrailingTrivia(SyntaxFactory.Space)
                    );

                spaced = true;
            }

            List<SyntaxNodeOrToken> parts = [];

            if (result.NameColon is not null)
            {
                parts.Add(result.NameColon);
            }

            if (result.RefKindKeyword.RawKind != 0)
            {
                parts.Add(result.RefKindKeyword);
            }

            parts.Add(result.Expression);

            (result, bool changed) =
                result.ReformatBoundaries(
                    parts,
                    BoundaryLayout.Structural(indentationWalker.GetIndentCount(node) + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, spaced || changed);
        }

        /// <summary>
        /// Predicts whether this argument will be multiline after formatting: it already spans lines, or its
        /// expression will. The argument never breaks on its own. Read-only.
        /// </summary>
        /// <example><c>x =&gt; { return x; }</c> returns true; <c>value: 1</c> returns false.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.HasMultilineSpan(cancellationToken)
            || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken);
    }
}
