using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class CatchClauseSyntaxExtensions
{
    private const uint InlineFilterHeaderLengthThreshold = 50;

    extension(CatchClauseSyntax node)
    {
        /// <summary>
        /// Places the catch declaration, filter and block. Joins a whitespace-only <c>catch</c>/<c>(</c> break
        /// with one space; protective trivia keeps <c>(</c> on its own line at the clause baseline + 1.
        /// The block always starts its own line at the clause baseline.
        /// Removes blank lines at these boundaries.
        /// </summary>
        /// <remarks>
        /// An inline <c>when</c> moves to the clause baseline + 1 when the header is multiline (a guarded
        /// <c>(</c>, a multiline declaration or filter), when the single-line header from <c>catch</c> through
        /// the filter exceeds 50 columns, or finally when the header line exceeds the maximum width.
        /// An authored break before <c>when</c> is kept at the same level.
        /// The containing try statement places the clause start; declaration, filter and block interiors
        /// remain unchanged.
        /// </remarks>
        /// <example>With clause level 2 and default options:
        /// <code>
        /// // Before:
        ///         catch
        ///             (System.Exception e) when (e.Data != null) { }
        /// // After (Changed = true):
        ///         catch (System.Exception e) when (e.Data != null)
        ///         { }
        /// // Before:
        ///         catch (System.Exception e) when (e.Message != null) { }
        /// // After (Changed = true; the header is 51 columns):
        ///         catch (System.Exception e)
        ///             when (e.Message != null)
        ///         { }
        /// </code>
        /// </example>
        internal (CatchClauseSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            (CatchClauseSyntax result, bool declarationChanged) =
                node.ReformatDeclarationStart(options, indentCount, newLine, cancellationToken);

            SyntaxNodeOrToken headerEnd =
                result.Filter is { } filter
                    ? filter
                    : result.Declaration is { } declaration
                        ? declaration
                        : result.CatchKeyword;

            (result, bool blockChanged) =
                result.ReformatBoundaries(
                    [headerEnd, result.Block],
                    BoundaryLayout.Structural(indentCount, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

            if (result.Filter is null)
            {
                return (result, declarationChanged || blockChanged);
            }

            (result, bool filterChanged) =
                result.ReformatFilterStart(
                    options,
                    indentCount,
                    newLine,
                    breakRequired: result.RequiresFilterSeparation(options, indentationWalker, cancellationToken),
                    cancellationToken
                );

            bool widthChanged = false;

            // Measured last: the block always starts its own line, so only the header line remains.
            if (result.IsFilterInline(cancellationToken)
                && (
                    indentationWalker.IsMaxLineLengthExceeded(node, result, options)
                    || (
                        !result.CatchKeyword.Span.ConnectsOnTheSameLineWith(
                            result.Filter!.GetLastToken().Span,
                            result.SyntaxTree,
                            cancellationToken
                        )
                        && indentationWalker.IsJoinedMaxLineLengthExceeded(
                            node,
                            result,
                            result.CatchKeyword,
                            result.Filter!.GetLastToken(),
                            options
                        )
                    )
                )
            )
            {
                (result, widthChanged) =
                    result.ReformatFilterStart(
                        options,
                        indentCount,
                        newLine,
                        breakRequired: true,
                        cancellationToken
                    );
            }

            return (
                result,
                declarationChanged
                || blockChanged
                || filterChanged
                || widthChanged
            );
        }

        /// <summary>
        /// Joins a whitespace-only break between <c>catch</c> and the declaration's <c>(</c> with one space;
        /// otherwise keeps the separated <c>(</c> at the clause baseline + 1 without blank lines before it.
        /// The declaration interior is unchanged; a declarationless clause is unchanged.
        /// </summary>
        /// <example>With clause level 2:
        /// <code>
        /// // Before:
        ///         catch
        ///
        ///             (System.Exception)
        /// // After (Changed = true):
        ///         catch (System.Exception)
        /// // Before:
        ///         catch // keep
        ///         (System.Exception)
        /// // After (Changed = true):
        ///         catch // keep
        ///             (System.Exception)
        /// </code>
        /// </example>
        private (CatchClauseSyntax Node, bool Changed) ReformatDeclarationStart(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.Declaration is not { } declaration)
            {
                return (node, false);
            }

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                node.CatchKeyword.JoinWhitespaceOnlyBoundary(
                    declaration.OpenParenToken,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            CatchClauseSyntax result =
                joined
                    ? node.WithCatchKeyword(node.CatchKeyword.WithTrailingTrivia(trailing))
                        .WithDeclaration(
                            declaration.WithOpenParenToken(declaration.OpenParenToken.WithLeadingTrivia(leading))
                        )
                    : node;

            (result, bool changed) =
                result.ReformatBoundaries(
                    [result.CatchKeyword, result.Declaration],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, joined || changed);
        }

        /// <summary>
        /// Places <c>when</c> after the declaration, or after <c>catch</c> without one: a separated or required
        /// break uses the clause baseline + 1 without blank lines; otherwise <c>when</c> stays inline.
        /// The filter interior is unchanged.
        /// </summary>
        /// <example>With clause level 2 and <c>breakRequired = true</c>:
        /// <code>
        /// // Before:
        ///         catch (System.Exception e) when (e.Data != null)
        /// // After (Changed = true):
        ///         catch (System.Exception e)
        ///             when (e.Data != null)
        /// </code>
        /// With <c>breakRequired = false</c>, the inline <c>when</c> is unchanged.
        /// </example>
        private (CatchClauseSyntax Node, bool Changed) ReformatFilterStart(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            bool breakRequired,
            CancellationToken cancellationToken
        )
        {
            SyntaxNodeOrToken preceding =
                node.Declaration is { } declaration
                    ? declaration
                    : node.CatchKeyword;

            return node.ReformatBoundaries(
                [preceding, node.Filter],
                BoundaryLayout.Structural(indentCount + 1, breakRequired),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>
        /// Tests the non-width filter separation triggers: a multiline header (a <c>catch</c>/<c>(</c> break,
        /// a multiline declaration or filter) or a single-line header from <c>catch</c> through the filter that
        /// exceeds 50 columns. Reads only header positions.
        /// </summary>
        /// <example>
        /// <code>
        /// // catch (System.Exception e) when (e.Source != null)   → false; 50 columns
        /// // catch (System.Exception e) when (e.Message != null)  → true; 51 columns
        /// // catch (
        /// //     System.Exception
        /// // ) when (a)                                           → true; multiline declaration
        /// </code>
        /// </example>
        private bool RequiresFilterSeparation(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            CatchFilterClauseSyntax filter = node.Filter!;

            bool multilineHeader =
                filter.WillBeMultiline(options, indentationWalker, cancellationToken)
                || (
                    node.Declaration is { } declaration
                    && (
                        declaration.WillBeMultiline(options, indentationWalker, cancellationToken)
                        || !node.CatchKeyword.Span.ConnectsOnTheSameLineWith(
                            declaration.OpenParenToken.Span,
                            node.SyntaxTree,
                            cancellationToken
                        )
                    )
                );

            return multilineHeader
                || (
                    node.IsFilterInline(cancellationToken)
                    && (
                        node.CatchKeyword.Span.ConnectsOnTheSameLineWith(
                            filter.GetLastToken().Span,
                            node.SyntaxTree,
                            cancellationToken
                        )
                            ? node.CatchKeyword.IsSyntaxWidthExceeded(
                                filter.GetLastToken(),
                                InlineFilterHeaderLengthThreshold,
                                options.IndentSize,
                                cancellationToken
                            )
                            : node.CatchKeyword.IsJoinedSyntaxWidthExceeded(
                                filter.GetLastToken(),
                                InlineFilterHeaderLengthThreshold,
                                options.IndentSize,
                                cancellationToken
                            )
                    )
                );
        }

        /// <summary>Tests whether <c>when</c> shares the line of the code before it.</summary>
        /// <example>
        /// <code>
        /// // catch (System.Exception e) when (a)  → true
        /// // catch (System.Exception e)
        /// //     when (a)                         → false
        /// </code>
        /// </example>
        private bool IsFilterInline(CancellationToken cancellationToken) =>
            node.Filter!.WhenKeyword.GetPreviousToken().Span.ConnectsOnTheSameLineWith(
                node.Filter.WhenKeyword.Span,
                node.SyntaxTree,
                cancellationToken
            );
    }

    extension(CatchClauseSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this catch clause's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// catch  (System.Exception)  { }
        /// // After:
        /// catch (System.Exception) { }
        /// ]]></code></example>
        internal (CatchClauseSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this catch clause's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.CatchKeyword) => InlineSeparator.Space,
                _ when left.Is(node.Declaration) => InlineSeparator.Space,
                _ => null
            };
    }
}
