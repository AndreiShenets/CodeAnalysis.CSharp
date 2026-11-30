using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class InterfaceDeclarationSyntaxExtensions
{
    extension(InterfaceDeclarationSyntax node)
    {
        /// <summary>
        /// Formats owned header, attribute, constraint, body and member boundaries at the supplied baseline.
        /// Applies body, section, whole-base, identifier, keyword and modifier width steps in order; child interiors remain delegated.
        /// </summary>
        /// <example>At baseline 0 and max_line_length = 33:
        /// <code><![CDATA[
        /// // Before:
        /// interface I<T> where T : class { }
        /// // After:
        /// interface I<T> where T : class
        /// { }
        /// ]]></code></example>
        internal (InterfaceDeclarationSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            // Read without a maximum width: a base list that spans lines only through breaks its entries will join
            // stays on the header; overlong lists follow the host's width order.
            bool? baseListStaysMultiline =
                node.BaseList?.StaysMultiline(new FormattingOptions(uint.MaxValue, options.IndentStyle, options.IndentSize, options.LineEnding), indentationWalker, cancellationToken);

            (InterfaceDeclarationSyntax result, bool changed) =
                node.ReformatStructure(
                    node.Members,
                    options,
                    indentationWalker,
                    indentCount,
                    baseListStaysMultiline,
                    newLine,
                    cancellationToken
                );

            (result, bool bodyChanged) =
                result.ReformatBodyForWidth(options, indentCount, newLine, cancellationToken);

            if (bodyChanged)
            {
                (result, _) =
                    result.ReformatStructure(
                        node.Members,
                        options,
                        indentationWalker,
                        indentCount,
                        baseListStaysMultiline,
                        newLine,
                        cancellationToken
                    );
            }

            (result, bool sectionChanged) =
                result.ReformatConstraintSectionForWidth(
                    result.ConstraintClauses,
                    result.GetSectionIndentCount(indentCount, cancellationToken),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool baseChanged) =
                result.ReformatBasePlacement(options, indentCount, baseListStaysMultiline, newLine, cancellationToken, forWidth: true);

            (result, bool identifierChanged) =
                result.ReformatIdentifierForWidth(options, indentCount, newLine, cancellationToken);

            (result, bool prefixChanged) =
                result.ReformatPrefixForWidth(options, indentCount, newLine, cancellationToken);

            bool reconciled = false;

            if (sectionChanged || baseChanged || identifierChanged || prefixChanged)
            {
                (result, reconciled) =
                    result.ReformatStructure(
                        node.Members,
                        options,
                        indentationWalker,
                        indentCount,
                        baseListStaysMultiline,
                        newLine,
                        cancellationToken
                    );
            }

            return (
                result,
                changed
                    || bodyChanged
                    || sectionChanged
                    || baseChanged
                    || identifierChanged
                    || prefixChanged
                    || reconciled
            );
        }

        /// <summary>
        /// Moves prefix parts that no longer share the identifier's line: the interface keyword and then modifiers
        /// after the first, right to left, while each part's line still exceeds width. The first part never moves.
        /// </summary>
        /// <example>At baseline 0 and max_line_length = 20:
        /// <code><![CDATA[
        /// // Before:
        /// public partial interface
        ///     ILongName;
        /// // After:
        /// public partial
        ///     interface
        ///     ILongName;
        /// // Before and after (parts on the identifier's line stay, unchanged):
        /// public partial interface I;
        /// ]]></code></example>
        private (InterfaceDeclarationSyntax Node, bool Changed) ReformatPrefixForWidth(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatHeaderPrefixForWidth(
                static declaration => [.. declaration.Modifiers, declaration.Keyword],
                static declaration => declaration.Identifier,
                indentCount + 1,
                options,
                newLine,
                cancellationToken
            );

        /// <summary>Moves an inline body below an overlong header, preserving compact braces and child interiors.</summary>
        /// <example>At baseline 0 and max_line_length = 33:
        /// <code><![CDATA[
        /// // Before:
        /// interface I<T> where T : class { }
        /// // After:
        /// interface I<T> where T : class
        /// { }
        /// ]]></code></example>
        private (InterfaceDeclarationSyntax Node, bool Changed) ReformatBodyForWidth(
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
                || !node.IsTypeDeclarationPlacementWidthExceeded(node.OpenBraceToken, options, cancellationToken)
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

        /// <summary>
        /// Moves an inline identifier to the flat continuation when its line still exceeds width.
        /// It stays after code not wider than one indentation level, since moving gains no width.
        /// Following-list attachment and interiors remain intact; separated identifiers remain unchanged.
        /// </summary>
        /// <example>At baseline 0 and max_line_length = 32:
        /// <code><![CDATA[
        /// // Before:
        /// public partial interface LongName<T>;
        /// // After:
        /// public partial interface
        ///     LongName<T>;
        /// ]]></code></example>
        private (InterfaceDeclarationSyntax Node, bool Changed) ReformatIdentifierForWidth(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (!node.Keyword.Span.ConnectsOnTheSameLineWith(node.Identifier.Span, node.SyntaxTree, cancellationToken)
                || !node.IsMaxLineLengthExceeded(options, node.Identifier, cancellationToken)
                || node.Identifier.FollowsNarrowLeftPart(options, cancellationToken)
            )
            {
                return (node, false);
            }

            return node.ReformatBoundaries(
                [node.Keyword, node.Identifier],
                BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>Establishes owned placement and attribute exterior width before ordinary header width steps.</summary>
        /// <example>At baseline 0 with default indentation:
        /// <code><![CDATA[
        /// // Before:
        /// interface I<T>
        /// where T : class { }
        /// // After:
        /// interface I<T>
        ///     where T : class
        /// { }
        /// ]]></code></example>
        private (InterfaceDeclarationSyntax Node, bool Changed) ReformatStructure(
            SyntaxList<MemberDeclarationSyntax> originalMembers,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            uint indentCount,
            bool? baseListStaysMultiline,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (InterfaceDeclarationSyntax result, bool headerChanged) =
                node.ReformatHeader(options, indentCount, newLine, cancellationToken);

            (result, bool baseChanged) =
                result.ReformatBasePlacement(options, indentCount, baseListStaysMultiline, newLine, cancellationToken);

            (result, bool sectionChanged) =
                result.ReformatConstraintSection(
                    options,
                    result.GetSectionIndentCount(indentCount, cancellationToken),
                    newLine,
                    cancellationToken
                );

            (result, bool bodyChanged) =
                result.ReformatBody(
                    originalMembers,
                    options,
                    indentationWalker,
                    indentCount,
                    baseListStaysMultiline,
                    newLine,
                    cancellationToken
                );

            (result, bool attributesChanged) =
                result.ReformatAttributeSequence(
                    options,
                    indentCount,
                    newLine,
                    cancellationToken,
                    result.AttributeLists.Count > 0
                        ? TextSpan.FromBounds(result.GetFirstHeaderToken().SpanStart, result.Span.End)
                            .IsMultilineAfterJoins(
                                null,
                                result.ConstraintClauses,
                                result.SyntaxTree,
                                cancellationToken,
                                baseListStaysMultiline == false ? result.BaseList : null
                            )
                        : null
                );

            return (result, headerChanged || baseChanged || sectionChanged || bodyChanged || attributesChanged);
        }

        /// <summary>
        /// Joins a whitespace-separated type-parameter opener and normalizes flat header continuations; the containing
        /// owner places the first token or attribute.
        /// </summary>
        /// <example>At baseline 0 with default indentation:
        /// <code><![CDATA[
        /// // Before:
        /// public
        /// interface
        /// I<T>;
        /// // After:
        /// public
        ///     interface
        ///     I<T>;
        /// ]]></code></example>
        private (InterfaceDeclarationSyntax Node, bool Changed) ReformatHeader(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (node, bool joined) = node.JoinListOpener(node.Identifier, node.TypeParameterList, cancellationToken);

            List<SyntaxNodeOrToken> parts = [.. node.Modifiers, node.Keyword, node.Identifier];

            if (node.TypeParameterList is { } typeParameters)
            {
                parts.Add(typeParameters);
            }

            (InterfaceDeclarationSyntax result, bool boundariesChanged) =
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
        /// Places the whole base list after a multiline preceding header, a list that is or will be chopped,
        /// or an overlong shared line.
        /// An authored trailing colon stays attached; entries and child interiors remain base-list-owned.
        /// </summary>
        /// <example>At baseline 0 with default indentation:
        /// <code><![CDATA[
        /// // Before:
        /// interface I<T> : IFirst<T>,
        ///     ISecond;
        /// // After:
        /// interface I<T>
        ///     : IFirst<T>,
        ///     ISecond;
        /// // Before (trailing colon):
        /// interface I<T> :
        ///     IFirst<T>;
        /// // After (unchanged):
        /// interface I<T> :
        ///     IFirst<T>;
        /// ]]></code></example>
        private (InterfaceDeclarationSyntax Node, bool Changed) ReformatBasePlacement(
            FormattingOptions options,
            uint indentCount,
            bool? baseListStaysMultiline,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken,
            bool forWidth = false
        )
        {
            if (node.BaseList is not { } baseList)
            {
                return (node, false);
            }

            SyntaxNodeOrToken preceding = node.GetHeaderBeforeBase();

            bool trailingColon =
                preceding.Span.ConnectsOnTheSameLineWith(baseList.ColonToken.Span, node.SyntaxTree, cancellationToken)
                && TextSpan.FromBounds(baseList.ColonToken.SpanStart, baseList.ColonToken.FullSpan.End)
                    .IsMultiline(node.SyntaxTree, cancellationToken);

            bool required =
                !trailingColon
                && (
                    TextSpan.FromBounds(node.GetFirstHeaderToken().SpanStart, preceding.Span.End)
                        .IsMultiline(node.SyntaxTree, cancellationToken)
                    || baseList.RequiresChopping(options, cancellationToken, baseListStaysMultiline)
                    || (
                        forWidth
                        && node.IsBasePlacementWidthExceeded(baseList, baseListStaysMultiline, options, cancellationToken)
                    )
                );

            return node.ReformatBoundaries(
                [preceding, baseList],
                BoundaryLayout.Structural(node.GetSectionIndentCount(indentCount, cancellationToken), required),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>
        /// Places braces and direct member starts with shared entry gaps, preserving member interiors.
        /// Compact empty braces stay intact; present semicolons retain inline versus standalone placement.
        /// </summary>
        /// <example>At baseline 0 with default indentation:
        /// <code>
        /// // Before:
        /// interface I { void M(); }
        /// // After:
        /// interface I
        /// {
        ///     void M();
        /// }
        /// </code></example>
        private (InterfaceDeclarationSyntax Node, bool Changed) ReformatBody(
            SyntaxList<MemberDeclarationSyntax> originalMembers,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            uint indentCount,
            bool? baseListStaysMultiline,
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
                    TextSpan.FromBounds(node.GetFirstHeaderToken().SpanStart, node.GetLastHeaderPart().Span.End)
                        .IsMultilineAfterJoins(
                            null,
                            node.ConstraintClauses,
                            node.SyntaxTree,
                            cancellationToken,
                            baseListStaysMultiline == false ? node.BaseList : null
                        );

                (node, changed) =
                    node.ReformatBoundaries(
                        [node.GetLastHeaderPart(), node.OpenBraceToken],
                        BoundaryLayout.Structural(
                            indentCount,
                            node.Members.Count > 0 || headerMultiline || bodyMultiline
                        ),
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
                        node.ReformatSectionGaps(
                            node.Members,
                            originalMembers,
                            options,
                            indentationWalker,
                            newLine,
                            cancellationToken
                        );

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

        private SyntaxToken GetFirstHeaderToken() =>
            node.Modifiers.Count > 0
                ? node.Modifiers[0]
                : node.Keyword;

        private SyntaxNodeOrToken GetHeaderBeforeBase() =>
            node.TypeParameterList?.AsSyntaxNodeOrToken() ?? node.Identifier;

        private SyntaxNodeOrToken GetLastHeaderPart() =>
            node.ConstraintClauses.Count > 0
                ? node.ConstraintClauses.Last()
                : node.BaseList?.AsSyntaxNodeOrToken() ?? node.GetHeaderBeforeBase();

        /// <summary>Resolves the constraint baseline from the header's own name placement.</summary>
        /// <example>At declaration baseline 0:
        /// <code><![CDATA[
        /// // Input (section baseline 1):
        /// interface I<T>;
        /// // Input (section baseline 2):
        /// interface
        ///     I<T>;
        /// ]]></code></example>
        private uint GetSectionIndentCount(uint indentCount, CancellationToken cancellationToken) =>
            indentCount
            + (
                node.GetFirstHeaderToken()
                    .Span
                    .ConnectsOnTheSameLineWith(node.Identifier.Span, node.SyntaxTree, cancellationToken)
                        ? 1u
                        : 2u
            );

        /// <summary>
        /// Places interface clause starts using the name's structural baseline. Observes the header span,
        /// including an inherited-interface list, without editing its interior or the final clause's exterior.
        /// </summary>
        /// <example>With section baseline 1 and default options:
        /// <code><![CDATA[
        /// // Before:
        /// interface I<T>
        /// where T : class { }
        /// // After:
        /// interface I<T>
        ///     where T : class { }
        /// ]]></code></example>
        internal (InterfaceDeclarationSyntax Node, bool Changed) ReformatConstraintSection(
            FormattingOptions options,
            uint sectionIndentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatConstraintSection(
                node.ConstraintClauses,
                node.GetFirstHeaderToken(),
                node.BaseList?.AsSyntaxNodeOrToken() ?? node.GetHeaderBeforeBase(),
                sectionIndentCount,
                options,
                newLine,
                cancellationToken
            );
    }

    extension(InterfaceDeclarationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this interface declaration's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [Obsolete]  public  partial  interface  I <T>  : B  where T : class  {  } ;
        /// // After:
        /// [Obsolete] public partial interface I<T> : B where T : class { };
        /// ]]></code></example>
        internal (InterfaceDeclarationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this interface declaration's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                // Before the base list and constraint arms, which would space the gap after them.
                _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
                _ when left.Is(node.Keyword) => InlineSeparator.Space,
                _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
                _ when left.Is(node.BaseList) => InlineSeparator.Space,
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when left.IsIn(node.Members) => InlineSeparator.Space,
                _ when left.Is(node.CloseBraceToken) => InlineSeparator.None,
                _ when right.Is(node.OpenBraceToken) => InlineSeparator.Space,
                _ when right.Is(node.BaseList) => InlineSeparator.Space,
                _ when right.Is(node.TypeParameterList) => InlineSeparator.None,
                _ when right.IsIn(node.ConstraintClauses) => InlineSeparator.Space,
                _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
                _ when right.Is(node.Keyword) => InlineSeparator.Space,
                _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ => null
            };
    }
}
