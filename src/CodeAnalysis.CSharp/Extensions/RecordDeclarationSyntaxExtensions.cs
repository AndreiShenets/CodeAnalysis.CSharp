using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class RecordDeclarationSyntaxExtensions
{
    extension(RecordDeclarationSyntax node)
    {
        /// <summary>
        /// Formats record-owned header, attribute, constraint, body and member boundaries at the supplied baseline.
        /// Joins positional parameters before classifying shape; places attributes before body, section, base-list and
        /// identifier, keyword and modifier width steps. Preserves record/class/struct spelling and all direct-child interiors.
        /// Covers both RecordDeclaration and RecordStructDeclaration through their shared syntax class.
        /// </summary>
        /// <example>With baseline 0, max_line_length = 31 and default indentation:
        /// <code><![CDATA[
        /// // Before:
        /// record C<T>(int Value) : B(Value), IMarker where T : class;
        /// // After:
        /// record C<T>(int Value)
        ///     : B(Value), IMarker
        ///     where T : class;
        /// ]]></code></example>
        internal (RecordDeclarationSyntax Node, bool Changed) ReformatLayout(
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

            (RecordDeclarationSyntax result, bool changed) =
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
        /// Moves prefix parts that no longer share the identifier's line: the class or struct keyword,
        /// then <c>record</c>, then modifiers after the first, right to left, while each part's line still exceeds
        /// width. Each keyword is its own part; the first part never moves.
        /// </summary>
        /// <example>At baseline 0 and max_line_length = 10:
        /// <code><![CDATA[
        /// // Before:
        /// public partial record class
        ///     LongName;
        /// // After:
        /// public
        ///     partial
        ///     record
        ///     class
        ///     LongName;
        /// // Before and after (parts on the identifier's line stay, unchanged):
        /// public partial record class R;
        /// ]]></code></example>
        private (RecordDeclarationSyntax Node, bool Changed) ReformatPrefixForWidth(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatHeaderPrefixForWidth(
                static declaration =>
                    declaration.ClassOrStructKeyword.RawKind != 0
                        ? [.. declaration.Modifiers, declaration.Keyword, declaration.ClassOrStructKeyword]
                        : [.. declaration.Modifiers, declaration.Keyword],
                static declaration => declaration.Identifier,
                indentCount + 1,
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Tests the record-owned header prefix retained when a compact nonempty positional-parameter list chops.
        /// Counts the current header line through the opening parenthesis with structural indentation; the
        /// parameter contents and following suffix will occupy later lines and do not justify identifier movement.
        /// Other layouts retain the caller's full-line width result. No child layout is generated or applied.
        /// </summary>
        /// <example>At baseline 0, max_line_length = 30 and default indentation:
        /// <code><![CDATA[
        /// // Input: public record Person(string FirstName, string LastName);
        /// // Retained prefix: public record Person(
        /// // Result: false; leave the identifier attached for the parameter owner's expected chop.
        ///
        /// // Input: public sealed partial record LongPersonName(string FirstName);
        /// // Retained prefix: public sealed partial record LongPersonName(
        /// // Result: true; the record identifier still needs to move.
        /// ]]></code></example>
        private bool IdentifierLineExceedsWidthAfterParameterChopping(
            FormattingOptions options,
            uint indentCount,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken prefix = node.GetLastPrefixToken();

            uint headerIndentCount =
                node.GetFirstHeaderToken().Span.ConnectsOnTheSameLineWith(
                    prefix.Span,
                    node.SyntaxTree,
                    cancellationToken
                )
                    ? indentCount
                    : indentCount + 1;

            return node.ParameterList is not { } parameters
                || !parameters.FitsAfterParameterChopping(
                    node,
                    prefix,
                    options,
                    headerIndentCount,
                    cancellationToken
                );
        }

        /// <summary>
        /// Moves an inline braced body below an overlong header before earlier header parts are expanded.
        /// Changes only the header/opener boundary; semicolon-only forms and already-separated bodies are unchanged.
        /// </summary>
        /// <example>At baseline 0 and max_line_length = 30:
        /// <code><![CDATA[
        /// // Before:
        /// record C<T> where T : class { }
        /// // After:
        /// record C<T> where T : class
        /// { }
        /// ]]></code></example>
        private (RecordDeclarationSyntax Node, bool Changed) ReformatBodyForWidth(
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
        /// Moves an overlong inline identifier below the record, record-class or record-struct prefix, unless the code
        /// before it is not wider than one indentation level, since moving gains no width.
        /// For a compact nonempty positional-parameter list on that line, measures only the prefix retained through
        /// its opener after expected chopping. Does not change attached-list interiors; prefix keywords move in a later
        /// step. An already-separated name is unchanged; the caller reconciles name-relative constraints after a move.
        /// </summary>
        /// <example>At baseline 0 and max_line_length = 35:
        /// <code><![CDATA[
        /// // Before:
        /// public partial record class LongName<T>;
        /// // After:
        /// public partial record class
        ///     LongName<T>;
        /// ]]></code></example>
        private (RecordDeclarationSyntax Node, bool Changed) ReformatIdentifierForWidth(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken prefix = node.GetLastPrefixToken();

            if (!prefix.Span.ConnectsOnTheSameLineWith(node.Identifier.Span, node.SyntaxTree, cancellationToken)
                || !node.IsMaxLineLengthExceeded(options, node.Identifier, cancellationToken)
                || node.Identifier.FollowsNarrowLeftPart(options, cancellationToken)
                || !node.IdentifierLineExceedsWidthAfterParameterChopping(options, indentCount, cancellationToken)
            )
            {
                return (node, false);
            }

            return node.ReformatBoundaries(
                [prefix, node.Identifier],
                BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>Applies required owned placement and attribute exterior width before ordinary header width steps.</summary>
        /// <example>At baseline 0, a separated positional opener rejoins before section classification:
        /// <code><![CDATA[
        /// // Before:
        /// record class C<T>
        ///     (int Value) where T : class;
        /// // After:
        /// record class C<T>(int Value) where T : class;
        /// ]]></code></example>
        private (RecordDeclarationSyntax Node, bool Changed) ReformatStructure(
            SyntaxList<MemberDeclarationSyntax> originalMembers,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            uint indentCount,
            bool? baseListStaysMultiline,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (RecordDeclarationSyntax result, bool headerChanged) =
                node.ReformatHeader(options, indentCount, newLine, cancellationToken);

            (result, bool baseChanged) =
                result.ReformatBasePlacement(options, indentCount, baseListStaysMultiline, newLine, cancellationToken);

            (result, bool sectionChanged) =
                result.ReformatConstraintSection(
                    result.ConstraintClauses,
                    result.GetFirstHeaderToken(),
                    result.BaseList?.AsSyntaxNodeOrToken() ?? result.GetHeaderBeforeBase(),
                    result.GetSectionIndentCount(indentCount, cancellationToken),
                    options,
                    newLine,
                    cancellationToken,
                    result.ParameterList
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
                                result.ParameterList,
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
        /// Joins whitespace-separated type-parameter and positional-parameter openers and normalizes flat header
        /// continuations, including an authored break before class or struct. The containing owner places the first
        /// header token or attribute; list interiors remain unchanged.
        /// </summary>
        /// <example>At baseline 0 with default indentation:
        /// <code><![CDATA[
        /// // Before:
        /// record
        /// class C<T> // positional parameters
        /// (int Value);
        /// // After:
        /// record
        ///     class C<T> // positional parameters
        ///     (int Value);
        /// ]]></code></example>
        private (RecordDeclarationSyntax Node, bool Changed) ReformatHeader(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (node, bool typeParametersJoined) =
                node.JoinListOpener(node.Identifier, node.TypeParameterList, cancellationToken);

            (node, bool parametersJoined) =
                node.JoinListOpener(
                    node.TypeParameterList?.GetLastToken() ?? node.Identifier,
                    node.ParameterList,
                    cancellationToken
                );

            bool joined = typeParametersJoined || parametersJoined;

            List<SyntaxNodeOrToken> parts = [.. node.Modifiers, node.Keyword];

            if (node.ClassOrStructKeyword.RawKind != 0)
            {
                parts.Add(node.ClassOrStructKeyword);
            }

            parts.Add(node.Identifier);

            if (node.TypeParameterList is { } typeParameters)
            {
                parts.Add(typeParameters);
            }

            if (node.ParameterList is { } parameterList)
            {
                parts.Add(parameterList);
            }

            (RecordDeclarationSyntax result, bool boundariesChanged) =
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
        /// An authored trailing colon stays attached; entries and their interiors remain base-list-owned.
        /// </summary>
        /// <example>At baseline 0 with default indentation:
        /// <code><![CDATA[
        /// // Before:
        /// record C<T>(int Value) : B<T, int>(Value),
        ///     IMarker;
        /// // After:
        /// record C<T>(int Value)
        ///     : B<T, int>(Value),
        ///     IMarker;
        /// ]]></code></example>
        private (RecordDeclarationSyntax Node, bool Changed) ReformatBasePlacement(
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
                        .IsMultilineAfterEmptyJoin(node.ParameterList, node.SyntaxTree, cancellationToken)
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
        /// Places braces and explicit direct member starts without shifting member interiors.
        /// Compact empty braces stay intact; present semicolons retain inline versus standalone placement.
        /// Synthesized record members introduce no source entries or gaps.
        /// </summary>
        /// <example>At baseline 0 with default indentation:
        /// <code>
        /// // Before:
        /// record class Counter(int Value) { public int Other; };
        /// // After:
        /// record class Counter(int Value)
        /// {
        ///     public int Other;
        /// };
        /// </code></example>
        private (RecordDeclarationSyntax Node, bool Changed) ReformatBody(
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
                            node.ParameterList,
                            node.ConstraintClauses,
                            node.SyntaxTree,
                            cancellationToken,
                            baseListStaysMultiline == false ? node.BaseList : null
                        );

                (node, changed) =
                    node.ReformatBoundaries(
                        [node.GetLastHeaderPart(), node.OpenBraceToken],
                        BoundaryLayout.Structural(indentCount, node.Members.Count > 0 || headerMultiline || bodyMultiline),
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

        private SyntaxToken GetLastPrefixToken() =>
            node.ClassOrStructKeyword.RawKind != 0
                ? node.ClassOrStructKeyword
                : node.Keyword;

        private SyntaxNodeOrToken GetHeaderBeforeBase() =>
            node.ParameterList?.AsSyntaxNodeOrToken()
            ?? node.TypeParameterList?.AsSyntaxNodeOrToken()
            ?? node.Identifier;

        private SyntaxNodeOrToken GetLastHeaderPart() =>
            node.ConstraintClauses.Count > 0
                ? node.ConstraintClauses.Last()
                : node.BaseList?.AsSyntaxNodeOrToken() ?? node.GetHeaderBeforeBase();

        /// <summary>Resolves the name-relative section baseline from the header's own token placement.</summary>
        /// <example>At declaration level 1, inline record C uses section level 2;
        /// record followed by class C on a continuation uses section level 3.</example>
        private uint GetSectionIndentCount(uint indentCount, CancellationToken cancellationToken) =>
            indentCount
            + (
                node.GetFirstHeaderToken()
                    .Span
                    .ConnectsOnTheSameLineWith(node.Identifier.Span, node.SyntaxTree, cancellationToken)
                        ? 1u
                        : 2u
            );
    }

    extension(RecordDeclarationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this record declaration's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [System.Obsolete] [System.Serializable]  public  record  C <T> (int Value)  where T : class  {  }
        /// // After:
        /// [System.Obsolete][System.Serializable] public record C<T>(int Value) where T : class { }
        /// ]]></code></example>
        internal (RecordDeclarationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this record declaration's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when left.Is(node.Keyword) => InlineSeparator.Space,
                _ when left.Is(node.ClassOrStructKeyword) => InlineSeparator.Space,
                _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
                _ when left.Is(node.CloseBraceToken) => InlineSeparator.None,
                _ when left.IsIn(node.Members) => InlineSeparator.Space,
                _ when right.Is(node.ParameterList) => InlineSeparator.None,
                _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
                _ when right.Is(node.TypeParameterList) => InlineSeparator.None,
                _ when right.Is(node.BaseList) => InlineSeparator.Space,
                _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
                _ when right.Is(node.Keyword) => InlineSeparator.Space,
                _ when right.Is(node.OpenBraceToken) => InlineSeparator.Space,
                _ when right.IsIn(node.ConstraintClauses) => InlineSeparator.Space,
                _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ => null
            };
    }
}
