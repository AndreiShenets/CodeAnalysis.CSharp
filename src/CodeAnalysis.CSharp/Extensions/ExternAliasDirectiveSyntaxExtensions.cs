using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ExternAliasDirectiveSyntaxExtensions
{
    /// <summary>
    /// Normalizes authored keyword and identifier continuations at the directive baseline +1,
    /// then places a protected standalone semicolon at the directive baseline.
    /// Joins a separated semicolon across whitespace only, preserving inline spacing and exterior trivia.
    /// No width-driven separation is selected. The containing owner supplies the directive's start level.
    /// </summary>
    /// <example>With indentCount = 0, default options and a metadata reference aliased as Library:
    /// <code>
    /// // Before:
    /// extern
    /// alias
    /// Library
    ///     ;
    /// // After:
    /// extern
    ///     alias
    ///     Library;
    /// // Before (a comment protects the semicolon):
    /// extern alias Library // reference
    /// ;
    /// // After (unchanged):
    /// extern alias Library // reference
    /// ;
    /// </code></example>
    internal static (ExternAliasDirectiveSyntax Node, bool Changed) ReformatLayout(
        this ExternAliasDirectiveSyntax node,
        FormattingOptions options,
        StructuralHonestyIndentationWalker indentationWalker,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    )
    {
        uint indentCount = indentationWalker.GetIndentCount(node);

        SyntaxToken identifier = node.Identifier;
        SyntaxToken semicolon = node.SemicolonToken;

        (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
            identifier.JoinWhitespaceOnlyBoundary(semicolon, default, cancellationToken);

        if (joined)
        {
            node =
                node.ReplaceTokens(
                    [identifier, semicolon],
                    (original, _) =>
                        original == identifier
                            ? original.WithTrailingTrivia(trailing)
                            : original.WithLeadingTrivia(leading)
                );
        }

        (ExternAliasDirectiveSyntax result, bool headerChanged) =
            node.ReformatBoundaries(
                [node.ExternKeyword, node.AliasKeyword, node.Identifier],
                BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                options,
                newLine,
                cancellationToken
            );

        (result, bool terminatorChanged) =
            result.ReformatBoundaries(
                [result.Identifier, result.SemicolonToken],
                BoundaryLayout.Structural(indentCount, breakRequired: false),
                options,
                newLine,
                cancellationToken
            );

        return (result, joined || headerChanged || terminatorChanged);
    }

    extension(ExternAliasDirectiveSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this extern alias directive's own parts to the separators of Roslyn's default
        /// C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// extern  alias  First ;
        /// // After:
        /// extern alias First;
        /// ]]></code></example>
        internal (ExternAliasDirectiveSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this extern alias directive's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.ExternKeyword) => InlineSeparator.Space,
                _ when left.Is(node.AliasKeyword) => InlineSeparator.Space,
                _ when left.Is(node.Identifier) => InlineSeparator.None,
                _ => null
            };
    }
}
