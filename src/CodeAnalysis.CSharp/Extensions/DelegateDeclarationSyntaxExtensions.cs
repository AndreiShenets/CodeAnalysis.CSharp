using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class DelegateDeclarationSyntaxExtensions
{
    extension(DelegateDeclarationSyntax node)
    {
        /// <summary>
        /// Formats delegate-owned header, attribute, constraint-start and semicolon boundaries at the supplied baseline.
        /// Applies required placement and section width before the parameter owner's width operation,
        /// then identifier and return-type fallbacks. Reconciles attached-list baselines through that same owner.
        /// Descendant traversal remains with the rewriter; parameter interiors remain with their own formatters.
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
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (DelegateDeclarationSyntax result, bool changed) =
                node.ReformatStructure(options, indentCount, newLine, cancellationToken);

            (result, bool sectionChanged) =
                result.ReformatConstraintSectionForWidth(
                    result.ConstraintClauses,
                    result.GetSectionIndentCount(indentCount, cancellationToken),
                    options,
                    newLine,
                    cancellationToken
                );

            bool parametersChanged = false;

            // Only compact-list chopping can shorten the current header line.
            // Authored multiline lists retain their independently owned normalization and diagnostic.
            if (result.ParameterList.Span.IsSingleLine(result.SyntaxTree, cancellationToken))
            {
                (result, parametersChanged) =
                    result.ReformatParameters(options, indentCount, newLine, cancellationToken);
            }

            (result, bool identifierChanged) =
                result.ReformatIdentifierForWidth(options, indentCount, newLine, cancellationToken);

            (result, bool returnTypeChanged) =
                result.ReformatReturnTypeForWidth(options, indentCount, newLine, cancellationToken);

            bool reconciled = false;

            if (sectionChanged || parametersChanged || identifierChanged || returnTypeChanged)
            {
                (result, reconciled) =
                    result.ReformatStructure(options, indentCount, newLine, cancellationToken);
            }

            bool parametersRebased = false;

            if (identifierChanged || returnTypeChanged)
            {
                (result, parametersRebased) =
                    result.ReformatParameters(options, indentCount, newLine, cancellationToken);
            }

            return (
                result,
                changed
                || sectionChanged
                || parametersChanged
                || identifierChanged
                || returnTypeChanged
                || reconciled
                || parametersRebased
            );
        }

        /// <summary>
        /// Delegates list normalization and width decisions to the parameter-list owner in the current header snapshot.
        /// Supplies the attached component's start baseline, or the flat continuation baseline for a protected detachment.
        /// Only the returned list is replaced; no parameter descendant is inspected or visited here.
        /// </summary>
        /// <example>At declaration baseline 0, max_line_length = 30, with default indentation:
        /// <code><![CDATA[
        /// // Before:
        /// delegate void D<T, U>(T first, U second)
        ///     where T : class
        ///     where U : class;
        /// // After:
        /// delegate void D<T, U>(
        ///     T first,
        ///     U second
        /// )
        ///     where T : class
        ///     where U : class;
        /// // Before (after identifier placement):
        /// delegate System.Action
        ///     LongDelegate<T>(
        ///     T value
        /// )
        ///         where T : class;
        /// // After:
        /// delegate System.Action
        ///     LongDelegate<T>(
        ///         T value
        ///     )
        ///         where T : class;
        /// ]]></code></example>
        private (DelegateDeclarationSyntax Node, bool Changed) ReformatParameters(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken preceding = node.TypeParameterList?.GetLastToken() ?? node.Identifier;
            SyntaxToken attachedStart = node.TypeParameterList?.GetFirstToken() ?? node.Identifier;

            uint parametersIndentCount =
                indentCount
                + (
                    preceding.Span.ConnectsOnTheSameLineWith(
                        node.ParameterList.Span,
                        node.SyntaxTree,
                        cancellationToken
                    )
                    && node.GetFirstHeaderToken().Span.ConnectsOnTheSameLineWith(
                        attachedStart.Span,
                        node.SyntaxTree,
                        cancellationToken
                    )
                        ? 0u
                        : 1u
                );

            (ParameterListSyntax parameters, bool changed) =
                node.ParameterList.Reformat(options, parametersIndentCount, newLine, cancellationToken);

            return changed ? (node.WithParameterList(parameters), true) : (node, false);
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
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (DelegateDeclarationSyntax result, bool headerChanged) =
                node.ReformatHeader(options, indentCount, newLine, cancellationToken);

            (result, bool sectionChanged) =
                result.ReformatConstraintSection(
                    result.ConstraintClauses,
                    result.GetFirstHeaderToken(),
                    result.ParameterList,
                    result.GetSectionIndentCount(indentCount, cancellationToken),
                    options,
                    newLine,
                    cancellationToken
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
                result.ReformatAttributeSequence(options, indentCount, newLine, cancellationToken);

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
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken previous = node.TypeParameterList?.GetLastToken() ?? node.Identifier;

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                previous.JoinWhitespaceOnlyBoundary(node.ParameterList, default, cancellationToken);

            if (joined)
            {
                SyntaxToken opener = node.ParameterList.OpenParenToken;

                node =
                    node.ReplaceTokens(
                        [previous, opener],
                        (original, _) =>
                            original == previous
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    );
            }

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

            if (result.ReturnType.Span.IsMultiline(result.SyntaxTree, cancellationToken))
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
        /// Does not split modifiers, move an already-separated type, or alter type interiors.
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
}
