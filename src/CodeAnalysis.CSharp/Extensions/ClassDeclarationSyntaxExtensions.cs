using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ClassDeclarationSyntaxExtensions
{
    extension(ClassDeclarationSyntax node)
    {
        /// <summary>
        /// Formats class-owned header, attribute, constraint, body and member boundaries at the supplied baseline.
        /// Joins primary parameters before classifying shape; places attributes before body, section, base-list and
        /// identifier, keyword and modifier width steps. Direct-child interiors remain unchanged and are visited separately by their own formatters.
        /// </summary>
        /// <example>With baseline 0, max_line_length = 30 and default indentation:
        /// <code><![CDATA[
        /// // Before:
        /// class C<T>(int value) : B(value), IMarker where T : class;
        /// // After:
        /// class C<T>(int value)
        ///     : B(value), IMarker
        ///     where T : class;
        /// ]]></code></example>
        internal (ClassDeclarationSyntax Node, bool Changed) ReformatLayout(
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

            (ClassDeclarationSyntax result, bool changed) =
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
        /// Moves prefix parts that no longer share the identifier's line: the class keyword and then modifiers
        /// after the first, right to left, while each part's line still exceeds width. The first part never moves.
        /// </summary>
        /// <example>At baseline 0 and max_line_length = 24:
        /// <code><![CDATA[
        /// // Before:
        /// public abstract partial class
        ///     ExceptionallyLongName;
        /// // After:
        /// public abstract partial
        ///     class
        ///     ExceptionallyLongName;
        /// // Before and after (parts on the identifier's line stay, unchanged):
        /// public abstract partial class C;
        /// ]]></code></example>
        private (ClassDeclarationSyntax Node, bool Changed) ReformatPrefixForWidth(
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

        /// <summary>
        /// Moves an inline braced body below an overlong header line before earlier header parts are expanded.
        /// Changes only the header/opener boundary, preserving compact braces and all body interiors.
        /// Semicolon-only forms and already-separated bodies are unchanged.
        /// </summary>
        /// <example>At baseline 0 and max_line_length = 29:
        /// <code><![CDATA[
        /// // Before:
        /// class C<T> where T : class { }
        /// // After:
        /// class C<T> where T : class
        /// { }
        /// ]]></code></example>
        private (ClassDeclarationSyntax Node, bool Changed) ReformatBodyForWidth(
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
        /// Moves an inline identifier component to the flat header continuation when its line still exceeds width.
        /// It stays after code not wider than one indentation level, since moving gains no width.
        /// For a compact nonempty primary-parameter list on that line, measures only the prefix retained through
        /// its opener after expected chopping. This predicts class placement without changing the list itself.
        /// Preserves following-list attachment and interiors; the caller reconciles name-relative constraints.
        /// An already-separated identifier remains unchanged even when its own text is unavoidably overlong.
        /// </summary>
        /// <example>At baseline 0 and max_line_length = 28:
        /// <code><![CDATA[
        /// // Before:
        /// public partial class LongName<T>;
        /// // After:
        /// public partial class
        ///     LongName<T>;
        /// ]]></code></example>
        private (ClassDeclarationSyntax Node, bool Changed) ReformatIdentifierForWidth(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (!node.Keyword.Span.ConnectsOnTheSameLineWith(node.Identifier.Span, node.SyntaxTree, cancellationToken)
                || !node.IsMaxLineLengthExceeded(options, node.Identifier, cancellationToken)
                || node.Identifier.FollowsNarrowLeftPart(options, cancellationToken)
                || !node.IdentifierLineExceedsWidthAfterParameterChopping(options, indentCount, cancellationToken)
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

        /// <summary>
        /// Tests the class-owned header prefix retained when a compact nonempty primary-parameter list chops.
        /// Counts the current header line through the opening parenthesis with structural indentation; the
        /// parameter contents and following suffix will occupy later lines and do not justify identifier movement.
        /// Other layouts retain the caller's full-line width result. No child layout is generated or applied.
        /// </summary>
        /// <example>At baseline 0, max_line_length = 30 and default indentation:
        /// <code><![CDATA[
        /// // Input: public partial class C<T>(int first, int second);
        /// // Retained prefix: public partial class C<T>(
        /// // Result: false; leave the identifier attached for the parameter owner's expected chop.
        ///
        /// // Input: public partial class LongName<T>(int first, int second);
        /// // Retained prefix: public partial class LongName<T>(
        /// // Result: true; the class identifier still needs to move.
        /// ]]></code></example>
        private bool IdentifierLineExceedsWidthAfterParameterChopping(
            FormattingOptions options,
            uint indentCount,
            CancellationToken cancellationToken
        )
        {
            uint headerIndentCount =
                node.GetFirstHeaderToken().Span.ConnectsOnTheSameLineWith(
                    node.Keyword.Span,
                    node.SyntaxTree,
                    cancellationToken
                )
                    ? indentCount
                    : indentCount + 1;

            return node.ParameterList is not { } parameters
                || !parameters.FitsAfterParameterChopping(
                    node,
                    node.Keyword,
                    options,
                    headerIndentCount,
                    cancellationToken
                );
        }

        /// <summary>Applies required owned placement and attribute exterior width before ordinary header width steps.</summary>
        /// <example>At baseline 0, a separated parameter opener rejoins before section classification:
        /// <code><![CDATA[
        /// // Before:
        /// class C<T>
        ///     (int value) where T : class;
        /// // After:
        /// class C<T>(int value) where T : class;
        /// ]]></code></example>
        private (ClassDeclarationSyntax Node, bool Changed) ReformatStructure(
            SyntaxList<MemberDeclarationSyntax> originalMembers,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            uint indentCount,
            bool? baseListStaysMultiline,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (ClassDeclarationSyntax result, bool headerChanged) =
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
        /// Joins whitespace-separated type-parameter and primary-parameter openers and normalizes flat header
        /// continuations.
        /// The containing owner places the first header token or attribute; list interiors remain delegated.
        /// </summary>
        /// <example>At baseline 0 with default indentation:
        /// <code><![CDATA[
        /// // Before:
        /// class
        /// C<T> // parameters
        /// (int value);
        /// // After:
        /// class
        ///     C<T> // parameters
        ///     (int value);
        /// ]]></code></example>
        private (ClassDeclarationSyntax Node, bool Changed) ReformatHeader(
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

            List<SyntaxNodeOrToken> parts = [.. node.Modifiers, node.Keyword, node.Identifier];

            if (node.TypeParameterList is { } typeParameters)
            {
                parts.Add(typeParameters);
            }

            if (node.ParameterList is { } parameterList)
            {
                parts.Add(parameterList);
            }

            (ClassDeclarationSyntax result, bool boundariesChanged) =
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
        /// An authored trailing colon stays attached; entries and all child interiors remain base-list-owned.
        /// </summary>
        /// <example>At baseline 0 with default indentation:
        /// <code><![CDATA[
        /// // Before:
        /// class C<T>(int value) : B<T, int>(value),
        ///     IMarker;
        /// // After:
        /// class C<T>(int value)
        ///     : B<T, int>(value),
        ///     IMarker;
        /// ]]></code></example>
        private (ClassDeclarationSyntax Node, bool Changed) ReformatBasePlacement(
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
        /// Places braces and direct member starts, applying shared entry gaps without shifting member interiors.
        /// Compact empty braces stay intact; present semicolons retain inline versus standalone placement.
        /// </summary>
        /// <example>At baseline 0 with default indentation:
        /// <code>
        /// // Before:
        /// class C
        /// {
        /// int value;
        /// void M()
        ///     { }
        /// int P => value;
        /// }
        /// // After:
        /// class C
        /// {
        ///     int value;
        ///
        ///     void M()
        ///     { }
        ///
        ///     int P => value;
        /// }
        /// </code></example>
        private (ClassDeclarationSyntax Node, bool Changed) ReformatBody(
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

        private SyntaxNodeOrToken GetHeaderBeforeBase() =>
            node.ParameterList?.AsSyntaxNodeOrToken()
            ?? node.TypeParameterList?.AsSyntaxNodeOrToken()
            ?? node.Identifier;

        private SyntaxNodeOrToken GetLastHeaderPart() =>
            node.ConstraintClauses.Count > 0
                ? node.ConstraintClauses.Last()
                : node.BaseList?.AsSyntaxNodeOrToken() ?? node.GetHeaderBeforeBase();

        /// <summary>Resolves the name-relative section baseline from this header's own token placement.</summary>
        /// <example>At declaration baseline 1, inline class C uses section level 2; class followed by C on another line uses 3.</example>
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
        /// Places class constraint starts using the shared section contract and the class-name baseline.
        /// Observes the header span, excluding attributes; preserves base-list, body, and clause interiors.
        /// </summary>
        /// <example>With section baseline 1 and default options:
        /// <code><![CDATA[
        /// // Before:
        /// class C<T>
        /// where T : class { }
        /// // After:
        /// class C<T>
        ///     where T : class { }
        /// ]]></code></example>
        internal (ClassDeclarationSyntax Node, bool Changed) ReformatConstraintSection(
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
                cancellationToken,
                node.ParameterList
            );
    }

    extension(ClassDeclarationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this class declaration's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// public  sealed  class  C <T, U> (int x)  : I  where T : class  where U : struct  {  } ;
        /// // After:
        /// public sealed class C<T, U>(int x) : I where T : class where U : struct { };
        /// ]]></code></example>
        internal (ClassDeclarationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this class declaration's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when left.Is(node.Keyword) => InlineSeparator.Space,
                _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
                _ when left.IsIn(node.Members) => InlineSeparator.Space,
                _ when left.Is(node.CloseBraceToken) => InlineSeparator.None,
                _ when right.Is(node.OpenBraceToken) => InlineSeparator.Space,
                _ when right.Is(node.TypeParameterList) => InlineSeparator.None,
                _ when right.IsIn(node.ConstraintClauses) => InlineSeparator.Space,
                _ when right.Is(node.BaseList) => InlineSeparator.Space,
                _ when right.Is(node.ParameterList) => InlineSeparator.None,
                _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
                _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
                _ when right.Is(node.Keyword) => InlineSeparator.Space,
                _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ => null
            };
    }
}
