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
        /// type/name break with one space and a whitespace-only break before an inline <c>)</c> with none.
        /// Removes blank lines at these boundaries.
        /// </summary>
        /// <remarks>
        /// The parentheses use the declaration baseline: the clause baseline, or its + 1 below a guarded
        /// <c>catch</c>. Authored breaks after <c>(</c> are preserved at baseline + 1 and put <c>)</c> on its own
        /// line at the baseline. A multiline header (a multiline type, protective trivia after the type or before
        /// <c>)</c>) also starts the type on its own line, unless it already starts exactly one indentation level
        /// after a line-leading <c>(</c>; a name kept apart by protective trivia continues the type at + 1.
        /// Finally, an over-width line breaks after an inline <c>(</c> and before <c>)</c>; a guarded <c>(</c>
        /// never breaks for width. The containing catch clause places <c>(</c>; type and name interiors remain
        /// unchanged.
        /// </remarks>
        /// <example>With clause level 2 and default options:
        /// <code>
        /// // Before:
        ///         catch (System.Exception
        ///             e
        ///         )
        /// // After (Changed = true):
        ///         catch (System.Exception e)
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

            bool contentMultiline = result.HasMultilineHeader(cancellationToken);

            // A separated ')' balances a separated or multiline header; otherwise a whitespace-only break joins back.
            (result, bool closerJoined) =
                contentMultiline || !result.IsHeaderInline(cancellationToken)
                    ? (result, false)
                    : result.JoinCloseParen(cancellationToken);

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
                || closerJoined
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
        /// Joins a whitespace-only break before <c>)</c> with no separator.
        /// Protective trivia leaves the boundary unchanged; the type and name are unchanged.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// (System.Exception e
        /// )
        /// // After (Changed = true):
        /// (System.Exception e)
        /// </code>
        /// <c>(System.Exception e // keep</c> followed by <c>)</c> is unchanged.
        /// </example>
        private (CatchDeclarationSyntax Node, bool Changed) JoinCloseParen(CancellationToken cancellationToken)
        {
            SyntaxToken last = node.GetHeaderLastToken();

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                last.JoinWhitespaceOnlyBoundary(node.CloseParenToken, default, cancellationToken);

            return joined
                ? (
                    node.ReplaceTokens(
                        [last, node.CloseParenToken],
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
        /// Tests whether the header from the type's first token through the name spans several lines.
        /// </summary>
        /// <example>
        /// <code>
        /// // (System.Exception e)              → false
        /// // (System.Exception // keep
        /// //     e)                            → true
        /// // (E&lt;
        /// //     int
        /// // &gt; e)                              → true
        /// </code>
        /// </example>
        private bool HasMultilineHeader(CancellationToken cancellationToken) =>
            !node.Type.GetFirstToken().Span.ConnectsOnTheSameLineWith(
                node.GetHeaderLastToken().Span,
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
}
