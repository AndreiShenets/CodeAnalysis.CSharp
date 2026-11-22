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
        /// A named value whose expression will be multiline moves below the name colon, intact; a ref-kind keyword
        /// moves with its expression and never splits from it. A name colon directly followed by code gets one
        /// space; other inline spacing is preserved. The parent places the argument; the name and expression
        /// interiors stay with their owners.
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
        /// // Before:
        ///             target: ref items[
        ///                 0
        ///             ]
        /// // After (the expression is multiline, so the value moves below the name colon):
        ///             target:
        ///                 ref items[
        ///                     0
        ///                 ]
        /// // Before and after (unchanged: an unnamed ref-kind keyword stays with its value):
        ///             ref items[
        ///                 0
        ///             ]
        /// ]]></code></example>
        internal (ArgumentSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.NameColon is null && node.RefKindKeyword.RawKind == 0)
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

            uint partIndentCount = indentationWalker.GetIndentCount(node) + 1;
            bool nameChanged = false;

            if (result.NameColon is not null)
            {
                bool valueBreakRequired =
                    node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken);

                SyntaxNodeOrToken valueStart =
                    result.RefKindKeyword.RawKind != 0
                        ? result.RefKindKeyword
                        : result.Expression;

                (result, nameChanged) =
                    result.ReformatBoundaries(
                        [result.NameColon, valueStart],
                        BoundaryLayout.Structural(partIndentCount, valueBreakRequired),
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            bool refKindChanged = false;

            if (result.RefKindKeyword.RawKind != 0)
            {
                (result, refKindChanged) =
                    result.ReformatBoundaries(
                        [result.RefKindKeyword, result.Expression],
                        BoundaryLayout.Structural(partIndentCount, breakRequired: false),
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            return (result, spaced || nameChanged || refKindChanged);
        }

        /// <summary>
        /// Predicts whether this argument will be multiline after formatting: a break remains between its own parts,
        /// or its name, ref-kind or expression part will be multiline. The argument never breaks on its own.
        /// Read-only.
        /// </summary>
        /// <example><c>x =&gt; { return x; }</c> returns true; <c>value: 1</c> returns false.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken);
    }

    extension(ArgumentSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this argument's own parts to the separators of Roslyn's default C# formatter.
        /// Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// first:  ref  value
        /// // After:
        /// first: ref value
        /// ]]></code></example>
        internal (ArgumentSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this argument's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.RefOrOutKeyword) => InlineSeparator.Space,
                _ when left.Is(node.NameColon) => InlineSeparator.Space,
                _ => null
            };
    }
}
