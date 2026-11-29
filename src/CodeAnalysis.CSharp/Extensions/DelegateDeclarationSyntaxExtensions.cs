using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class DelegateDeclarationSyntaxExtensions
{
    extension(DelegateDeclarationSyntax node)
    {
        /// <summary>
        /// Formats delegate-owned header, attribute, constraint-start and semicolon boundaries at the supplied baseline.
        /// Applies required placement and section width without formatting child interiors.
        /// Parameter and generic-list normalization, width and rebasing belong to their ordinary visitors.
        /// </summary>
        /// <example>With default options at declaration baseline 0:
        /// <code><![CDATA[
        /// // Before:
        /// delegate void D<T>
        /// (T value)
        /// where T : class;
        /// // After:
        /// delegate void D<T>(T value)
        ///     where T : class;
        /// ]]></code></example>
        internal (DelegateDeclarationSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            // Read on the registered node, without a maximum width: a type whose only breaks its owners will join
            // keeps the header together, and width reductions stay with the header's own steps.
            bool typeStaysMultiline =
                node.ReturnType.StaysMultiline(
                    new FormattingOptions(uint.MaxValue, options.IndentStyle, options.IndentSize, options.LineEnding),
                    indentationWalker,
                    cancellationToken
                );

            (DelegateDeclarationSyntax result, bool changed) =
                node.ReformatStructure(options, indentCount, typeStaysMultiline, newLine, cancellationToken);

            (result, bool sectionChanged) =
                result.ReformatConstraintSectionForWidth(
                    result.ConstraintClauses,
                    result.GetSectionIndentCount(indentCount, cancellationToken),
                    options,
                    newLine,
                    cancellationToken
                );

            bool reconciled = false;

            if (sectionChanged)
            {
                (result, reconciled) =
                    result.ReformatStructure(options, indentCount, typeStaysMultiline, newLine, cancellationToken);
            }

            (result, bool headerWidthChanged) =
                result.ReformatHeaderForWidth(options, indentCount, newLine, cancellationToken);

            return (result, changed || sectionChanged || reconciled || headerWidthChanged);
        }

        /// <summary>
        /// Applies identifier, whole-return-type, delegate-keyword and modifier width fallbacks, right to left,
        /// after owned placement and section width. The first header part never moves.
        /// For an inline nonempty parameter list, measures the prefix retained through its opener after chopping.
        /// A fitting retained prefix leaves header placement unchanged for the independent child visitors.
        /// Reconciles owned section starts and exterior placement without changing attached-list interiors.
        /// Subsequent ordinary child traversal resolves list boundaries at any changed header baseline.
        /// </summary>
        /// <example>At declaration baseline 0, max_line_length = 30, with default indentation:
        /// <code><![CDATA[
        /// // Before:
        /// delegate System.Action LongDelegate<T>(
        ///     T value
        /// )
        ///     where T : class;
        /// // After:
        /// delegate System.Action
        ///     LongDelegate<T>(
        ///     T value
        /// )
        ///         where T : class;
        /// // Before and after this operation (unchanged at max_line_length = 22):
        /// delegate void D(int x);
        /// // The retained prefix "delegate void D(" fits; the parameter visitor owns later chopping.
        /// ]]></code></example>
        private (DelegateDeclarationSyntax Node, bool Changed) ReformatHeaderForWidth(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken firstHeader = node.GetFirstHeaderToken();

            if (node.ParameterList.FitsAfterParameterChopping(
                    node,
                    firstHeader,
                    options,
                    indentCount,
                    cancellationToken
                )
            )
            {
                return (node, false);
            }

            (DelegateDeclarationSyntax result, bool identifierChanged) =
                node.ReformatIdentifierForWidth(options, indentCount, newLine, cancellationToken);

            (result, bool returnTypeChanged) =
                result.ReformatReturnTypeForWidth(options, indentCount, newLine, cancellationToken);

            // The width steps have just placed the return type, so its current span is its layout.
            bool typeStaysMultiline = result.ReturnType.HasMultilineSpan(cancellationToken);

            bool reconciled = false;

            if (identifierChanged || returnTypeChanged)
            {
                (result, reconciled) =
                    result.ReformatStructure(options, indentCount, typeStaysMultiline, newLine, cancellationToken);
            }

            bool keywordsChanged = false;

            // The keyword and modifiers wrap only once the return type no longer shares their line.
            bool returnTypeSeparated =
                !result.DelegateKeyword
                    .Span
                    .ConnectsOnTheSameLineWith(result.ReturnType.GetFirstToken().Span, result.SyntaxTree, cancellationToken);

            for (int index = result.Modifiers.Count; returnTypeSeparated && index > 0; index--)
            {
                SyntaxToken part =
                    index == result.Modifiers.Count
                        ? result.DelegateKeyword
                        : result.Modifiers[index];

                if (!part.GetPreviousToken().Span.ConnectsOnTheSameLineWith(part.Span, result.SyntaxTree, cancellationToken)
                    || !result.IsMaxLineLengthExceeded(options, part, cancellationToken)
                    || part.FollowsNarrowLeftPart(options, cancellationToken)
                )
                {
                    continue;
                }

                (result, _) =
                    result.ReformatBoundaries(
                        [result.Modifiers[index - 1], part],
                        BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                (result, _) = result.ReformatStructure(options, indentCount, typeStaysMultiline, newLine, cancellationToken);
                keywordsChanged = true;
            }

            return (result, identifierChanged || returnTypeChanged || reconciled || keywordsChanged);
        }

        /// <summary>
        /// Settles header joins and continuations, then clause starts and the terminator before attribute placement.
        /// Only the name-relative section adds a level to a continued identifier; the semicolon uses the declaration baseline.
        /// </summary>
        /// <example>At declaration baseline 0 with default options:
        /// <code><![CDATA[
        /// // Before:
        /// [System.Obsolete] delegate void
        /// D<T>() where T : class
        ///     ;
        /// // After:
        /// [System.Obsolete]
        /// delegate void
        ///     D<T>()
        ///         where T : class
        /// ;
        /// ]]></code></example>
        private (DelegateDeclarationSyntax Node, bool Changed) ReformatStructure(
            FormattingOptions options,
            uint indentCount,
            bool typeStaysMultiline,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (DelegateDeclarationSyntax result, bool headerChanged) =
                node.ReformatHeader(options, indentCount, typeStaysMultiline, newLine, cancellationToken);

            (result, bool sectionChanged) =
                result.ReformatConstraintSection(
                    result.ConstraintClauses,
                    result.GetFirstHeaderToken(),
                    result.ParameterList,
                    result.GetSectionIndentCount(indentCount, cancellationToken),
                    options,
                    newLine,
                    cancellationToken,
                    result.ParameterList
                );

            SyntaxNodeOrToken lastHeaderPart =
                result.ConstraintClauses.Count > 0
                    ? result.ConstraintClauses.Last()
                    : result.ParameterList;

            (result, bool terminatorChanged) =
                result.ReformatBoundaries(
                    [lastHeaderPart, result.SemicolonToken],
                    BoundaryLayout.Structural(indentCount, breakRequired: false),
                    options,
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
                                cancellationToken
                            )
                        : null
                );

            return (result, headerChanged || sectionChanged || terminatorChanged || attributesChanged);
        }

        /// <summary>
        /// Joins the parameter opener across whitespace only, preserving protected detachment and generic-opener breaks.
        /// Normalizes direct header boundaries at one flat continuation level without shifting child interiors.
        /// A multiline return type requires separation from both the delegate keyword and the identifier.
        /// </summary>
        /// <example>At declaration baseline 0 with default options:
        /// <code><![CDATA[
        /// // Before:
        /// delegate
        /// void D<T>
        /// (T value);
        /// // After:
        /// delegate
        ///     void D<T>(T value);
        /// // Before (return-type interior already formatted at its continuation baseline):
        /// delegate System.Collections.Generic.IEnumerable<
        ///         T
        ///     > D<T>();
        /// // After:
        /// delegate
        ///     System.Collections.Generic.IEnumerable<
        ///         T
        ///     >
        ///     D<T>();
        /// // Before (a comment protects the opener):
        /// delegate void D<T> // parameters
        ///     (T value);
        /// // After (unchanged):
        /// delegate void D<T> // parameters
        ///     (T value);
        /// ]]></code></example>
        private (DelegateDeclarationSyntax Node, bool Changed) ReformatHeader(
            FormattingOptions options,
            uint indentCount,
            bool typeStaysMultiline,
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

            List<SyntaxNodeOrToken> parts =
                [.. node.Modifiers, node.DelegateKeyword, node.ReturnType, node.Identifier];

            if (node.TypeParameterList is { } typeParameters)
            {
                parts.Add(typeParameters);
            }

            parts.Add(node.ParameterList);

            (DelegateDeclarationSyntax result, bool boundariesChanged) =
                node.ReformatBoundaries(
                    parts,
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            bool returnTypeChanged = false;

            if (typeStaysMultiline)
            {
                (result, returnTypeChanged) =
                    result.ReformatBoundaries(
                        [result.DelegateKeyword, result.ReturnType, result.Identifier],
                        BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            return (result, joined || boundariesChanged || returnTypeChanged);
        }

        /// <summary>
        /// Moves an inline identifier to the header continuation when its current declaration-bounded line is overlong.
        /// It stays after code not wider than one indentation level, since moving gains no width.
        /// Already-separated identifiers and following list interiors remain unchanged.
        /// </summary>
        /// <example>At baseline 0 and max_line_length = 30:
        /// <code><![CDATA[
        /// // Before:
        /// delegate System.Action LongDelegateName();
        /// // After:
        /// delegate System.Action
        ///     LongDelegateName();
        /// ]]></code></example>
        private (DelegateDeclarationSyntax Node, bool Changed) ReformatIdentifierForWidth(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (!node.ReturnType.Span.ConnectsOnTheSameLineWith(node.Identifier.Span, node.SyntaxTree, cancellationToken)
                || !node.IsMaxLineLengthExceeded(options, node.Identifier, cancellationToken)
                || node.Identifier.FollowsNarrowLeftPart(options, cancellationToken)
            )
            {
                return (node, false);
            }

            return node.ReformatBoundaries(
                [node.ReturnType, node.Identifier],
                BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>
        /// Moves the whole return type below the delegate keyword if its first line remains overlong after name movement.
        /// Does not move an already-separated type or alter type interiors; keyword and modifier steps follow separately.
        /// </summary>
        /// <example>At baseline 0 and max_line_length = 38:
        /// <code><![CDATA[
        /// // Before:
        /// public delegate System.Collections.IEnumerator
        ///     D();
        /// // After:
        /// public delegate
        ///     System.Collections.IEnumerator
        ///     D();
        /// ]]></code></example>
        private (DelegateDeclarationSyntax Node, bool Changed) ReformatReturnTypeForWidth(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken first = node.ReturnType.GetFirstToken();

            if (!node.DelegateKeyword.Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, cancellationToken)
                || !node.IsMaxLineLengthExceeded(options, first, cancellationToken)
            )
            {
                return (node, false);
            }

            return node.ReformatBoundaries(
                [node.DelegateKeyword, node.ReturnType],
                BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );
        }

        private SyntaxToken GetFirstHeaderToken() =>
            node.Modifiers.Count > 0
                ? node.Modifiers[0]
                : node.DelegateKeyword;

        /// <summary>Resolves clause starts one level beyond the identifier's structural header baseline.</summary>
        /// <example>At declaration level 1, an inline name gives section level 2; a continued name gives level 3.</example>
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

    extension(DelegateDeclarationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this delegate declaration's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [A] [B(false)]  public  delegate  void  D <T> ()  where T : class ;
        /// // After:
        /// [A][B(false)] public delegate void D<T>() where T : class;
        /// ]]></code></example>
        internal (DelegateDeclarationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this delegate declaration's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.DelegateKeyword) => InlineSeparator.Space,
                _ when left.Is(node.ReturnType) => InlineSeparator.Space,
                _ when left.Is(node.Identifier) => InlineSeparator.None,
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when left.Is(node.TypeParameterList) => InlineSeparator.None,
                _ when right.Is(node.DelegateKeyword) => InlineSeparator.Space,
                _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
                _ when right.IsIn(node.ConstraintClauses) => InlineSeparator.Space,
                _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
                _ => null
            };
    }
}
