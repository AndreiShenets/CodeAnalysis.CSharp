using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ExtensionBlockDeclarationSyntaxExtensions
{
    extension(ExtensionBlockDeclarationSyntax node)
    {
        /// <summary>
        /// Formats extension-owned header, constraint, body and member boundaries at the supplied baseline.
        /// Joins the receiver opener before classifying shape, then applies body and section width steps.
        /// Receiver, type-parameter, clause and member interiors remain unchanged and are visited by their own formatters.
        /// </summary>
        /// <example>At baseline 1, max_line_length = 40 and default indentation:
        /// <code><![CDATA[
        /// // Before:
        ///     extension<T>(T value) where T : class { }
        /// // After:
        ///     extension<T>(T value)
        ///         where T : class
        ///     { }
        /// ]]></code></example>
        internal (ExtensionBlockDeclarationSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            (ExtensionBlockDeclarationSyntax result, bool changed) =
                node.ReformatStructure(options, indentCount, newLine, cancellationToken);

            (result, bool bodyChanged) =
                result.ReformatBodyForWidth(options, indentCount, newLine, cancellationToken);

            if (bodyChanged)
            {
                (result, _) = result.ReformatStructure(options, indentCount, newLine, cancellationToken);
            }

            (result, bool sectionChanged) =
                result.ReformatConstraintSectionForWidth(
                    result.ConstraintClauses,
                    indentCount + 1,
                    options,
                    newLine,
                    cancellationToken
                );

            bool reconciled = false;

            if (sectionChanged)
            {
                (result, reconciled) =
                    result.ReformatStructure(options, indentCount, newLine, cancellationToken);
            }

            return (result, changed || bodyChanged || sectionChanged || reconciled);
        }

        /// <summary>
        /// Moves an inline braced body below an overlong header line before the constraint section is expanded.
        /// Changes only the header/opener boundary, preserving compact braces and all body interiors.
        /// Already-separated bodies are unchanged.
        /// </summary>
        /// <example>At baseline 1 and max_line_length = 44:
        /// <code><![CDATA[
        /// // Before:
        ///     extension<T>(T value) where T : class { }
        /// // After:
        ///     extension<T>(T value) where T : class
        ///     { }
        /// ]]></code></example>
        private (ExtensionBlockDeclarationSyntax Node, bool Changed) ReformatBodyForWidth(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.OpenBraceToken.RawKind == 0
                || !node.GetLastHeaderPart().Span.ConnectsOnTheSameLineWith(
                    node.OpenBraceToken.Span,
                    node.SyntaxTree,
                    cancellationToken
                )
                || !node.IsMaxLineLengthExceeded(options, node.OpenBraceToken, cancellationToken)
            )
            {
                return (node, false);
            }

            return node.ReformatBoundaries(
                [node.GetLastHeaderPart(), node.OpenBraceToken],
                BoundaryLayout.Structural(indentCount, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>Applies required owned header, section and body placement before width steps.</summary>
        /// <example>At baseline 1, a separated receiver opener rejoins before section classification:
        /// <code><![CDATA[
        /// // Before:
        ///     extension<T>
        ///         (T value) where T : class { }
        /// // After:
        ///     extension<T>(T value) where T : class { }
        /// ]]></code></example>
        private (ExtensionBlockDeclarationSyntax Node, bool Changed) ReformatStructure(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (ExtensionBlockDeclarationSyntax result, bool headerChanged) =
                node.ReformatHeader(options, indentCount, newLine, cancellationToken);

            (result, bool sectionChanged) =
                result.ReformatConstraintSection(options, indentCount, newLine, cancellationToken);

            (result, bool bodyChanged) =
                result.ReformatBody(options, indentCount, newLine, cancellationToken);

            return (result, headerChanged || sectionChanged || bodyChanged);
        }

        /// <summary>
        /// Joins a whitespace-separated receiver opener to the preceding header component and normalizes
        /// separated type-parameter/receiver starts to the flat header continuation. List interiors remain delegated.
        /// </summary>
        /// <example>At baseline 1 with default indentation:
        /// <code><![CDATA[
        /// // Before:
        ///     extension
        /// <T> // receiver
        /// (T value)
        /// // After:
        ///     extension
        ///         <T> // receiver
        ///         (T value)
        /// ]]></code></example>
        private (ExtensionBlockDeclarationSyntax Node, bool Changed) ReformatHeader(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool joined = false;

            if (node.ParameterList is { } parameters)
            {
                SyntaxToken previous = node.TypeParameterList?.GetLastToken() ?? node.Keyword;

                (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                    previous.JoinWhitespaceOnlyBoundary(parameters, default, cancellationToken);

                if (changed)
                {
                    SyntaxToken opener = parameters.OpenParenToken;

                    node =
                        node.ReplaceTokens(
                            [previous, opener],
                            (original, _) =>
                                original == previous
                                    ? original.WithTrailingTrivia(trailing)
                                    : original.WithLeadingTrivia(leading)
                        );

                    joined = true;
                }
            }

            List<SyntaxNodeOrToken> parts = [node.Keyword];

            if (node.TypeParameterList is { } typeParameters)
            {
                parts.Add(typeParameters);
            }

            if (node.ParameterList is { } parameterList)
            {
                parts.Add(parameterList);
            }

            (ExtensionBlockDeclarationSyntax result, bool boundariesChanged) =
                node.ReformatBoundaries(
                    parts,
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, joined || boundariesChanged);
        }

        /// <summary>
        /// Places braces and direct member starts, applying shared entry gaps without shifting member interiors.
        /// Compact empty braces stay intact; a present semicolon retains inline versus standalone placement.
        /// </summary>
        /// <example>At baseline 1 with default indentation:
        /// <code>
        /// // Before:
        ///     extension(string value) { public int A() => 1; public int B() => 2; };
        /// // After:
        ///     extension(string value)
        ///     {
        ///         public int A() => 1;
        ///         public int B() => 2;
        ///     };
        /// </code></example>
        private (ExtensionBlockDeclarationSyntax Node, bool Changed) ReformatBody(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool changed = false;

            if (node.OpenBraceToken.RawKind != 0)
            {
                bool bodyMultiline =
                    TextSpan.FromBounds(node.OpenBraceToken.SpanStart, node.CloseBraceToken.Span.End)
                        .IsMultiline(node.SyntaxTree, cancellationToken);

                bool headerMultiline =
                    TextSpan.FromBounds(node.Keyword.SpanStart, node.GetLastHeaderPart().Span.End)
                        .IsMultilineAfterJoins(null, node.ConstraintClauses, node.SyntaxTree, cancellationToken);

                bool openerBreakRequired =
                    node.Members.Count > 0
                    || headerMultiline
                    || bodyMultiline;

                (node, changed) =
                    node.ReformatBoundaries(
                        [node.GetLastHeaderPart(), node.OpenBraceToken],
                        BoundaryLayout.Structural(indentCount, openerBreakRequired),
                        options,
                        newLine,
                        cancellationToken
                    );

                if (node.Members.Count > 0)
                {
                    (node, bool firstChanged) =
                        node.ReformatBoundaries(
                            [node.OpenBraceToken, node.Members[0]],
                            BoundaryLayout.BlockStart(indentCount + 1),
                            options,
                            newLine,
                            cancellationToken
                        );

                    (node, bool membersChanged) =
                        node.ReformatBoundaries(
                            node.Members,
                            BoundaryLayout.Grouped(indentCount + 1, breakRequired: true),
                            options,
                            newLine,
                            cancellationToken
                        );

                    (node, bool gapsChanged) =
                        node.ReformatSectionGaps(node.Members, newLine, cancellationToken);

                    changed |= firstChanged || membersChanged || gapsChanged;
                }

                SyntaxNodeOrToken previous =
                    node.Members.Count > 0 ? node.Members.Last() : node.OpenBraceToken;

                BoundaryLayout closingLayout =
                    node.Members.Count > 0
                        ? BoundaryLayout.BlockEnd(indentCount, indentCount + 1)
                        : BoundaryLayout.EmptyBlock(indentCount, indentCount + 1, bodyMultiline);

                (node, bool closerChanged) =
                    node.ReformatBoundaries(
                        [previous, node.CloseBraceToken],
                        closingLayout,
                        options,
                        newLine,
                        cancellationToken
                    );

                changed |= closerChanged;
            }

            if (node.SemicolonToken.RawKind != 0)
            {
                SyntaxNodeOrToken previous =
                    node.CloseBraceToken.RawKind != 0 ? node.CloseBraceToken : node.GetLastHeaderPart();

                (node, bool terminatorChanged) =
                    node.ReformatBoundaries(
                        [previous, node.SemicolonToken],
                        BoundaryLayout.Structural(indentCount, breakRequired: false),
                        options,
                        newLine,
                        cancellationToken
                    );

                changed |= terminatorChanged;
            }

            return (node, changed);
        }

        private SyntaxNodeOrToken GetHeaderBeforeSection() =>
            node.ParameterList?.AsSyntaxNodeOrToken()
            ?? node.TypeParameterList?.AsSyntaxNodeOrToken()
            ?? node.Keyword;

        private SyntaxNodeOrToken GetLastHeaderPart() =>
            node.ConstraintClauses.Count > 0
                ? node.ConstraintClauses.Last()
                : node.GetHeaderBeforeSection();

        /// <summary>
        /// Places constraint starts using the extension declaration's baseline, not either list's closing line.
        /// Preserves clause interiors, the final exterior boundary, and all other extension boundaries.
        /// The caller applies clause-owned joins before classifying the section.
        /// </summary>
        /// <example>At declaration level 1 with default options:
        /// <code><![CDATA[
        /// // Before:
        ///     extension<T>(T value)
        /// where T : class  { }
        /// // After (section boundary only):
        ///     extension<T>(T value)
        ///         where T : class  { }
        /// ]]></code></example>
        internal (ExtensionBlockDeclarationSyntax Node, bool Changed) ReformatConstraintSection(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatConstraintSection(
                node.ConstraintClauses,
                node.Keyword,
                node.GetHeaderBeforeSection(),
                indentCount + 1,
                options,
                newLine,
                cancellationToken
            );
    }
}
