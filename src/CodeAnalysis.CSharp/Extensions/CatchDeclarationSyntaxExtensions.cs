using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class CatchDeclarationSyntaxExtensions
{
    extension(CatchDeclarationSyntax node)
    {
        /// <summary>
        /// Places the catch declaration's type, name and <c>)</c> inside its parentheses. Joins a whitespace-only
        /// type/name break with one space.
        /// Removes blank lines at these boundaries.
        /// </summary>
        /// <remarks>
        /// The parentheses use the declaration baseline: the clause baseline, or its + 1 below a guarded <c>catch</c>.
        /// Authored breaks after <c>(</c> are preserved at baseline + 1 and put <c>)</c> on its own line at the
        /// baseline. A multiline header (a type that will be multiline, protective trivia after the type, or a break before
        /// <c>)</c>) also starts the type on its own line, unless it already starts exactly one indentation level after
        /// a line-leading <c>(</c>; a name kept apart by protective trivia continues the type at + 1. Finally, an
        /// over-width line breaks after an inline <c>(</c> and before <c>)</c>; a guarded <c>(</c> never breaks for
        /// width. The containing catch clause places <c>(</c>; type and name interiors remain unchanged.
        /// </remarks>
        /// <example>With clause level 2 and default options:
        /// <code>
        /// // Before (the name joins; the authored break before ')' keeps the parentheses separated):
        ///         catch (System.Exception
        ///             e
        ///         )
        /// // After (Changed = true):
        ///         catch (
        ///             System.Exception e
        ///         )
        /// // Before:
        ///         catch (System.Exception // keep
        ///             e)
        /// // After (Changed = true):
        ///         catch (
        ///             System.Exception // keep
        ///                 e
        ///         )
        /// </code>
        /// </example>
        internal (CatchDeclarationSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);
            bool leading = indentationWalker.IsLeading(node);

            (CatchDeclarationSyntax result, bool nameJoined) = node.JoinName(cancellationToken);

            // The type's prediction, not its current span: a type that will chop makes the header multiline, and a
            // break its owner will join does not count. Protective trivia keeps the name apart.
            bool contentMultiline =
                node.Type.WillBeMultiline(options, indentationWalker, cancellationToken)
                || result.HasSeparatedName(cancellationToken);

            // An authored break before ')' keeps the parentheses separated.
            bool closerKeptApart =
                !result.GetHeaderLastToken().Span.ConnectsOnTheSameLineWith(
                    result.CloseParenToken.Span,
                    result.SyntaxTree,
                    cancellationToken
                );

            // A type one level after a line-leading '(' aligns with its continuation lines.
            bool headerAligned =
                leading
                && result.Type.GetFirstToken().StartsOneIndentLevelAfter(
                    result.OpenParenToken,
                    options,
                    cancellationToken
                );

            (result, bool headerChanged) =
                result.ReformatBoundaries(
                    [result.OpenParenToken, result.Type],
                    BoundaryLayout.Structural(
                        indentCount + 1,
                        breakRequired: (contentMultiline || closerKeptApart) && !headerAligned
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            bool nameChanged = false;

            if (!result.Identifier.IsKind(SyntaxKind.None))
            {
                (result, nameChanged) =
                    result.ReformatBoundaries(
                        [result.Type, result.Identifier],
                        BoundaryLayout.Structural(indentCount + 2, breakRequired: false),
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            (result, bool closerChanged) =
                result.ReformatBoundaries(
                    [result.GetHeaderLastToken(), result.CloseParenToken],
                    BoundaryLayout.Structural(
                        indentCount,
                        breakRequired:
                            contentMultiline
                            || closerKeptApart
                            || !result.IsHeaderInline(cancellationToken)
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            bool widthChanged = false;

            if (!leading
                && result.IsHeaderInline(cancellationToken)
                && indentationWalker.IsMaxLineLengthExceeded(node, result, options)
            )
            {
                (result, bool headerBroken) =
                    result.ReformatBoundaries(
                        [result.OpenParenToken, result.Type],
                        BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                (result, bool closerBroken) =
                    result.ReformatBoundaries(
                        [result.GetHeaderLastToken(), result.CloseParenToken],
                        BoundaryLayout.Structural(indentCount, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                widthChanged = headerBroken || closerBroken;
            }

            return (
                result,
                nameJoined
                || headerChanged
                || nameChanged
                || closerChanged
                || widthChanged
            );
        }

        /// <summary>
        /// Joins a whitespace-only break between the type and name with one space.
        /// Protective trivia and a nameless declaration leave the declaration unchanged.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// (System.Exception
        ///     e)
        /// // After (Changed = true):
        /// (System.Exception e)
        /// </code>
        /// <c>(System.Exception // keep</c> followed by <c>e)</c> is unchanged.
        /// </example>
        private (CatchDeclarationSyntax Node, bool Changed) JoinName(CancellationToken cancellationToken)
        {
            if (node.Identifier.IsKind(SyntaxKind.None))
            {
                return (node, false);
            }

            SyntaxToken last = node.Type.GetLastToken();

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                last.JoinWhitespaceOnlyBoundary(
                    node.Identifier,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            return joined
                ? (
                    node.ReplaceTokens(
                        [last, node.Identifier],
                        (original, _) =>
                            original == last
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    ),
                    true
                )
                : (node, false);
        }

        /// <summary>
        /// Tests whether the name starts a line after the type; after the name join, only protective trivia keeps it
        /// there.
        /// </summary>
        /// <example>
        /// <code>
        /// // (System.Exception e)              → false
        /// // (System.Exception // keep
        /// //     e)                            → true
        /// // (System.Exception)                → false: no name
        /// </code>
        /// </example>
        private bool HasSeparatedName(CancellationToken cancellationToken) =>
            !node.Identifier.IsKind(SyntaxKind.None)
            && !node.Type.GetLastToken().Span.ConnectsOnTheSameLineWith(
                node.Identifier.Span,
                node.SyntaxTree,
                cancellationToken
            );

        /// <summary>Tests whether the type starts on the <c>(</c> line.</summary>
        /// <example>
        /// <code>
        /// // (System.Exception e)  → true
        /// // (
        /// //     System.Exception e → false
        /// </code>
        /// </example>
        private bool IsHeaderInline(CancellationToken cancellationToken) =>
            node.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                node.Type.GetFirstToken().Span,
                node.SyntaxTree,
                cancellationToken
            );

        /// <summary>Returns the name, or the type's last token for a nameless declaration.</summary>
        /// <example><c>e</c> in <c>(System.Exception e)</c>; <c>Exception</c> in <c>(System.Exception)</c>.</example>
        private SyntaxToken GetHeaderLastToken() =>
            node.Identifier.IsKind(SyntaxKind.None)
                ? node.Type.GetLastToken()
                : node.Identifier;
    }

    extension(CatchDeclarationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this catch declaration's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// ( System.Exception  e )
        /// // After:
        /// (System.Exception e)
        /// ]]></code></example>
        internal (CatchDeclarationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this catch declaration's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ when left.Is(node.Identifier) => InlineSeparator.None,
                _ when right.Is(node.Identifier) => InlineSeparator.Space,
                _ when right.Is(node.CloseParenToken) => InlineSeparator.None,
                _ => null
            };
    }
}
