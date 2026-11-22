using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ParameterSyntaxExtensions
{
    extension(ParameterSyntax node)
    {
        /// <summary>
        /// Formats the parameter's own part boundaries and attribute exterior at the list-established parameter
        /// baseline. Separated modifiers, type, name and default keep their authored breaks at baseline + 1 without
        /// gaps; a type that will be multiline always separates from the modifiers before it and the name after it.
        /// The whole attribute sequence splits at the baseline when physically multiline, when the remainder is
        /// multiline, or when the parameter starts its line and that line exceeds the width. A still-overlong leading
        /// parameter then moves its name, type and modifiers to baseline + 1, right to left, unless its default
        /// value's own split after <c>=</c> would fit. A default equals alone on its line first joins the name with one
        /// space at a whitespace-only boundary. The containing list owns the parameter start and separators;
        /// attribute-list, type and default interiors stay child-owned.
        /// </summary>
        /// <example>At parameter baseline 2 with default options and max_line_length = 40:
        /// <code><![CDATA[
        /// // Before:
        /// class C
        /// {
        ///     void M(
        ///         ref
        ///     int value,
        ///         [In] ref
        ///
        ///     int other,
        ///         ref System.Collections.Generic.List<int> valueName
        ///     )
        ///     { }
        /// }
        /// // After:
        /// class C
        /// {
        ///     void M(
        ///         ref
        ///             int value,
        ///         [In]
        ///         ref
        ///             int other,
        ///         ref System.Collections.Generic.List<int>
        ///             valueName
        ///     )
        ///     { }
        /// }
        /// ]]></code>
        /// The last parameter keeps its type after <c>ref</c>, which is not wider than one indentation level.</example>
        internal (ParameterSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            (ParameterSyntax joinedNode, bool equalsJoined) =
                node.Default is { } initializer
                    ? node.JoinLoneEquals(initializer, cancellationToken)
                    : (node, false);

            bool typeMultiline = node.Type?.WillBeMultiline(options, indentationWalker, cancellationToken) ?? false;

            (ParameterSyntax result, bool changed) =
                joinedNode.ReformatPartBoundaries(
                    options,
                    indentCount + 1,
                    typeMultiline,
                    newLine,
                    cancellationToken
                );

            changed |= equalsJoined;

            bool leading = indentationWalker.IsLeading(node);

            if (result.AttributeLists.Count > 0)
            {
                (result, bool attributesChanged) =
                    result.ReformatAttributeExterior(
                        options,
                        indentCount,
                        leading && indentationWalker.IsMaxLineLengthExceeded(node, result, options),
                        newLine,
                        cancellationToken
                    );

                changed |= attributesChanged;
            }

            // Each part's own line is measured by the shared step; after an attribute split the parameter's
            // first line holds only attributes.
            if (!leading || result.FitsAfterDefaultSplit(options, indentCount, cancellationToken))
            {
                return (result, changed);
            }

            (result, bool partsChanged) =
                result.ReformatHeaderPartsForWidth(
                    static parameter => parameter.GetHeaderParts(),
                    static parameter => parameter,
                    indentCount,
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, changed || partsChanged);
        }

        /// <summary>
        /// Normalizes the boundaries between modifiers, type, name and default: an authored break places the
        /// following part at the supplied continuation level and removes gaps; inline spacing and comment-guarded
        /// placement are preserved. A type predicted multiline on the original parameter requires breaks on both
        /// sides; its interior is unchanged.
        /// </summary>
        /// <example>At continuation level 3 with default options:
        /// <code><![CDATA[
        /// // Before:
        ///         this
        ///
        ///     ref int value
        ///   = 1
        /// // After:
        ///         this
        ///             ref int value
        ///             = 1
        /// // Before:
        ///         ref System.Collections.Generic.List<
        ///                 int
        ///             > list
        /// // After:
        ///         ref
        ///             System.Collections.Generic.List<
        ///                 int
        ///             >
        ///             list
        /// // Before and after (unchanged):
        ///         in  int value = 1
        /// ]]></code></example>
        private (ParameterSyntax Node, bool Changed) ReformatPartBoundaries(
            FormattingOptions options,
            uint continuationIndentCount,
            bool typeMultiline,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (ParameterSyntax result, bool changed) =
                node.ReformatBoundaries(
                    node.GetLayoutParts(),
                    BoundaryLayout.Attached(continuationIndentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            if (result.Type is not { } type || !typeMultiline)
            {
                return (result, changed);
            }

            List<SyntaxNodeOrToken> separated = [];

            if (result.Modifiers.Count > 0)
            {
                separated.Add(result.Modifiers[result.Modifiers.Count - 1]);
            }

            separated.Add(type);

            if (!result.Identifier.Span.IsEmpty)
            {
                separated.Add(result.Identifier);
            }

            (result, bool typeSeparated) =
                result.ReformatBoundaries(
                    separated,
                    BoundaryLayout.Attached(continuationIndentCount, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, changed || typeSeparated);
        }

        /// <summary>
        /// Normalizes the inter-list and last-list/following-token boundaries at the parameter baseline, then splits
        /// the whole sequence when it is physically multiline, the remainder is multiline, or width requires it.
        /// Like other list entries, the parameter keeps no blank-line grouping inside its attribute exterior.
        /// </summary>
        /// <example>At parameter baseline 2 with default options:
        /// <code><![CDATA[
        /// // Before:
        ///         [In]
        ///
        ///         [Out] ref int value
        /// // After:
        ///         [In]
        ///         [Out]
        ///         ref int value
        /// // Before and after (unchanged):
        ///         [In] [Out] ref int value
        /// ]]></code></example>
        private (ParameterSyntax Node, bool Changed) ReformatAttributeExterior(
            FormattingOptions options,
            uint indentCount,
            bool splitForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            List<SyntaxNodeOrToken> parts = [];

            foreach (AttributeListSyntax list in node.AttributeLists)
            {
                parts.Add(list);
            }

            SyntaxToken following = node.AttributeLists.Last().CloseBracketToken.GetNextToken();
            parts.Add(following);

            (ParameterSyntax result, bool changed) =
                node.ReformatBoundaries(
                    parts,
                    BoundaryLayout.Attached(indentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            bool remainderMultiline =
                !result.AttributeLists.Last()
                    .CloseBracketToken
                    .GetNextToken()
                    .Span
                    .ConnectsOnTheSameLineWith(result.GetLastToken().Span, result.SyntaxTree, cancellationToken);

            (ParameterSyntax sequenced, bool sequenceChanged) =
                result.NormalizeAttributeSequence(
                    options,
                    indentCount,
                    newLine,
                    cancellationToken,
                    remainderMultiline || splitForWidth
                );

            return (sequenced, changed || sequenceChanged);
        }

        /// <summary>
        /// Predicts whether the default value's own split after an inline trailing <c>=</c> leaves the name line
        /// fitting, so the parameter keeps its header parts. Generates no clause layout.
        /// </summary>
        /// <example>At parameter baseline 2 with max_line_length = 40:
        /// <code><![CDATA[
        /// // Input: in System.Int32 valueName = 12345
        /// // Result: true; "        in System.Int32 valueName =" fits.
        /// // Input: in System.Collections.Generic.List<int> listName = null
        /// // Result: false; the line through '=' still exceeds 40.
        /// ]]></code></example>
        private bool FitsAfterDefaultSplit(
            FormattingOptions options,
            uint indentCount,
            CancellationToken cancellationToken
        )
        {
            if (node.Default is not { } initializer)
            {
                return false;
            }

            SyntaxNodeOrToken first = node.GetHeaderParts()[0];
            SyntaxToken firstPart = first.IsToken ? first.AsToken() : first.AsNode()!.GetFirstToken();

            uint lineIndentCount =
                firstPart.Span.ConnectsOnTheSameLineWith(node.Identifier.Span, node.SyntaxTree, cancellationToken)
                    ? indentCount
                    : indentCount + 1;

            return initializer.FitsAfterValueSplit(
                node,
                node.Identifier,
                options,
                lineIndentCount,
                cancellationToken
            );
        }

        /// <summary>
        /// Predicts whether this parameter will be multiline after its own formatting: a break remains between its
        /// direct parts (attribute lists, modifiers, type, name, default), or one of its child parts will be
        /// multiline. A break inside a type that the type's owner will join does not count. Read-only.
        /// </summary>
        /// <example>
        /// <code>
        /// int
        ///     [,] values     // false: the rank break joins
        /// int // keep
        ///     [,] values     // true: the guarded rank stays separated
        /// ref
        ///     int value      // true: the authored part break stays
        /// </code></example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken);

        /// <summary>Returns modifiers, type and name when present. Type-only case entries have no name boundary.</summary>
        /// <example>
        /// <c>[In] scoped ref int value = 1</c> returns <c>scoped</c>, <c>ref</c>, <c>int</c>, <c>value</c>.
        /// </example>
        private List<SyntaxNodeOrToken> GetHeaderParts()
        {
            List<SyntaxNodeOrToken> parts = [];

            foreach (SyntaxToken modifier in node.Modifiers)
            {
                parts.Add(modifier);
            }

            if (node.Type is { } type)
            {
                parts.Add(type);
            }

            if (!node.Identifier.Span.IsEmpty)
            {
                parts.Add(node.Identifier);
            }

            return parts;
        }

        /// <summary>Returns the header parts followed by the optional default clause.</summary>
        /// <example><c>in int value = 1</c> returns <c>in</c>, <c>int</c>, <c>value</c>, <c>= 1</c>.</example>
        private List<SyntaxNodeOrToken> GetLayoutParts()
        {
            List<SyntaxNodeOrToken> parts = node.GetHeaderParts();

            if (node.Default is { } initializer)
            {
                parts.Add(initializer);
            }

            return parts;
        }
    }

    extension(ParameterSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this parameter's own parts to the separators of Roslyn's default C# formatter.
        /// Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [In] [Out]  ref  @C  @x
        /// // After:
        /// [In][Out] ref @C @x
        /// ]]></code></example>
        internal (ParameterSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this parameter's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Type) => InlineSeparator.Space,
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when left.Is(node.Identifier) => InlineSeparator.Space,
                _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when right.Is(node.Type) => InlineSeparator.Space,
                _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
                _ => null
            };
    }
}
