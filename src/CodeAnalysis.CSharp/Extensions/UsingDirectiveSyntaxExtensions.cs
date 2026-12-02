using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class UsingDirectiveSyntaxExtensions
{
    extension(UsingDirectiveSyntax node)
    {
        /// <summary>
        /// Normalizes directive-owned header, alias-target and semicolon boundaries at the supplied start level.
        /// Header continuations use that level +1; a separated alias target continues from the alias's own start.
        /// Joins an unprotected separated semicolon without a separator, preserving inline spacing and child interiors.
        /// After required layout, an overwidth inline alias target moves intact to its alias-relative continuation.
        /// Nonalias directives have no width fallback; already-separated targets and unavoidable overlength remain.
        /// The containing owner retains directive-start placement and exterior grouping.
        /// </summary>
        /// <example>With indentCount = 0 and default options:
        /// <code>
        /// // Before:
        /// using
        /// Text =
        /// System.String
        ///     ;
        /// // After:
        /// using
        ///     Text =
        ///         System.String;
        /// // Before (a comment protects the semicolon):
        /// using System // import
        /// ;
        /// // After (unchanged):
        /// using System // import
        /// ;
        /// </code></example>
        internal (UsingDirectiveSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            bool aliasWillBeMultiline =
                node.Alias?.WillBeMultiline(options, indentationWalker, cancellationToken) == true;

            // A target whose only breaks its owners will join is measured on its joined line.
            bool targetJoins = node.NamespaceOrType.WillJoinToOneLine(options, indentationWalker, cancellationToken);

            SyntaxToken lastTargetToken = node.NamespaceOrType.GetLastToken();
            SyntaxToken semicolon = node.SemicolonToken;

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                lastTargetToken.JoinWhitespaceOnlyBoundary(semicolon, default, cancellationToken);

            if (joined)
            {
                node =
                    node.ReplaceTokens(
                        [lastTargetToken, semicolon],
                        (original, _) =>
                            original == lastTargetToken
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    );
            }

            (UsingDirectiveSyntax result, bool headerChanged) =
                node.ReformatHeader(options, indentCount, newLine, cancellationToken);

            bool targetChanged = false;

            if (result.Alias is { } alias)
            {
                (result, targetChanged) =
                    result.ReformatBoundaries(
                        [alias, result.NamespaceOrType],
                        BoundaryLayout.Structural(
                            result.GetAliasTargetIndentCount(indentCount, aliasWillBeMultiline, cancellationToken),
                            breakRequired: false
                        ),
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            (result, bool terminatorChanged) =
                result.ReformatBoundaries(
                    [result.NamespaceOrType, result.SemicolonToken],
                    BoundaryLayout.Structural(indentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool widthChanged) =
                result.ReformatAliasTargetForWidth(
                    options,
                    indentCount,
                    aliasWillBeMultiline,
                    targetJoins,
                    newLine,
                    cancellationToken
                );

            return (result, joined || headerChanged || targetChanged || terminatorChanged || widthChanged);
        }

        /// <summary>
        /// Places separated direct header components at one flat continuation level without joining authored breaks.
        /// The alias is one opaque component; its target has a separate alias-relative boundary.
        /// A nonalias namespace or type is the final header component and keeps its interior unchanged.
        /// </summary>
        /// <example>At directive baseline 0 with default formatting options and unsafe compilation enabled:
        /// <code>
        /// // Before:
        /// global
        /// using
        /// static
        /// unsafe
        /// System.Math;
        /// // After:
        /// global
        ///     using
        ///     static
        ///     unsafe
        ///     System.Math;
        /// </code></example>
        private (UsingDirectiveSyntax Node, bool Changed) ReformatHeader(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            List<SyntaxNodeOrToken> parts = [];

            if (node.GlobalKeyword.RawKind != 0)
            {
                parts.Add(node.GlobalKeyword);
            }

            parts.Add(node.UsingKeyword);

            if (node.StaticKeyword.RawKind != 0)
            {
                parts.Add(node.StaticKeyword);
            }

            if (node.UnsafeKeyword.RawKind != 0)
            {
                parts.Add(node.UnsafeKeyword);
            }

            if (node.Alias is { } alias)
            {
                parts.Add(alias);
            }
            else
            {
                parts.Add(node.NamespaceOrType);
            }

            return node.ReformatBoundaries(
                parts,
                BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>
        /// Moves only an inline alias target's start when its current directive-bounded line exceeds the limit.
        /// Measures after required joins and indentation, including inline spacing and boundary/trailing comments.
        /// Does not split the alias header or target interiors, or move an already-separated target again.
        /// An alias that stays multiline (an authored leading equals with its target) is left unchanged. A target that
        /// <paramref name="targetJoins"/> is measured on its joined line.
        /// </summary>
        /// <example>At directive baseline 0 and max_line_length = 43:
        /// <code>
        /// // Before:
        /// using Name = System.Collections.Specialized;
        /// // After:
        /// using Name =
        ///     System.Collections.Specialized;
        /// </code>
        /// A previously continued alias adds another level to its target. Width cannot further split
        /// an already-separated target or the remaining overlong header.
        /// Unchanged (barrier: the authored leading equals keeps its target):
        /// <code>
        /// using Name
        ///     = System.Collections.Specialized;
        /// </code>
        /// </example>
        private (UsingDirectiveSyntax Node, bool Changed) ReformatAliasTargetForWidth(
            FormattingOptions options,
            uint indentCount,
            bool aliasWillBeMultiline,
            bool targetJoins,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken targetStart = node.NamespaceOrType.GetFirstToken();

            if (node.Alias is not { } alias
                || aliasWillBeMultiline
                || !alias.Span.ConnectsOnTheSameLineWith(node.NamespaceOrType.Span, node.SyntaxTree, cancellationToken)
                || !(
                    (targetJoins
                        ? node.IsJoinedPartLineExceeded(options, targetStart, node.NamespaceOrType, cancellationToken)
                        : null)
                    ?? node.IsMaxLineLengthExceeded(options, targetStart, cancellationToken)
                )
            )
            {
                return (node, false);
            }

            return node.ReformatBoundaries(
                [alias, node.NamespaceOrType],
                BoundaryLayout.Structural(
                    node.GetAliasTargetIndentCount(indentCount, aliasWillBeMultiline, cancellationToken),
                    breakRequired: true
                ),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>
        /// Resolves a separated alias target one level beyond the alias component's structural start,
        /// or two levels when the alias will stay multiline (its equals continues below the name).
        /// Uses only the directive and alias starts and the alias's own multiline prediction, never authored
        /// indentation or the equals token's column. Requires an alias child in the supplied snapshot.
        /// </summary>
        /// <example>
        /// At directive baseline 0, using Text = System.String; gives target continuation 1.
        /// In the authored layout below, the alias starts at level 1 and its target continuation is 2:
        /// <code>
        /// using
        ///     Text = System.String;
        /// </code>
        /// A separated equals below a protected alias name gives target continuation 2 at directive baseline 0:
        /// <code>
        /// using Text // name
        ///     = // target
        ///         System.String;
        /// </code>
        /// </example>
        private uint GetAliasTargetIndentCount(
            uint indentCount,
            bool aliasWillBeMultiline,
            CancellationToken cancellationToken
        ) =>
            indentCount
            + (
                node.GetFirstToken()
                    .Span
                    .ConnectsOnTheSameLineWith(node.Alias!.Span, node.SyntaxTree, cancellationToken)
                        ? 1u
                        : 2u
            )
            + (aliasWillBeMultiline ? 1u : 0u);
    }

    extension(UsingDirectiveSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this using directive's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// global  using  unsafe  Pointer =  int* ;
        /// // After:
        /// global using unsafe Pointer = int*;
        /// ]]></code></example>
        internal (UsingDirectiveSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this using directive's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.UsingKeyword) => InlineSeparator.Space,
                _ when left.Is(node.Name) => InlineSeparator.None,
                _ when left.Is(node.Alias) => InlineSeparator.Space,
                _ when left.Is(node.GlobalKeyword) => InlineSeparator.Space,
                _ when left.Is(node.NamespaceOrType) => InlineSeparator.None,
                _ when left.Is(node.StaticKeyword) => InlineSeparator.Space,
                _ when left.Is(node.UnsafeKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}
