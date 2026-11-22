using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class FunctionPointerParameterSyntaxExtensions
{
    extension(FunctionPointerParameterSyntax node)
    {
        /// <summary>
        /// Formats the boundaries between the entry's modifiers and type at entry baseline B. An authored break keeps
        /// the following part on its own line at B + 1 with gaps removed; inline spacing stays. A type that will be
        /// multiline always separates from the modifiers. A still-overlong leading entry then moves its parts to
        /// B + 1, right to left, while the first part stays and a part after code not wider than one indentation
        /// level stays. The list places the entry start; the type interior stays with its owner.
        /// </summary>
        /// <example>At entry level 2 and max_line_length = 55:
        /// <code><![CDATA[
        /// // Before:
        ///         ref
        ///
        ///         int,
        ///         in System.Tuple<
        ///                 int
        ///             >,
        ///         ref readonly System.Threading.CancellationToken,
        /// // After:
        ///         ref
        ///             int,
        ///         in
        ///             System.Tuple<
        ///                 int
        ///             >,
        ///         ref readonly
        ///             System.Threading.CancellationToken,
        /// // Before and after (unchanged):
        ///         ref  int
        /// ]]></code></example>
        internal (FunctionPointerParameterSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.Modifiers.Count == 0)
            {
                return (node, false);
            }

            uint continuationIndentCount = indentationWalker.GetIndentCount(node) + 1;

            (FunctionPointerParameterSyntax result, bool changed) =
                node.ReformatBoundaries(
                    node.GetParts(),
                    BoundaryLayout.Attached(continuationIndentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            if (node.Type.WillBeMultiline(options, indentationWalker, cancellationToken))
            {
                (result, bool separated) =
                    result.ReformatBoundaries(
                        [result.Modifiers[result.Modifiers.Count - 1], result.Type],
                        BoundaryLayout.Attached(continuationIndentCount, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                changed |= separated;
            }

            if (!indentationWalker.IsLeading(node))
            {
                return (result, changed);
            }

            (result, bool moved) =
                result.ReformatEntryPartsForWidth(
                    node,
                    static parameter => parameter.GetParts(),
                    continuationIndentCount,
                    indentationWalker,
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, changed || moved);
        }

        /// <summary>
        /// Predicts whether this entry will be multiline after its own formatting: a break remains between its
        /// parts, or the type will be multiline. Read-only.
        /// </summary>
        /// <example>
        /// <code>
        /// ref int              // false
        /// ref
        ///     int              // true: the authored break stays
        /// </code></example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken);

        /// <summary>Returns the modifiers followed by the type.</summary>
        /// <example><c>ref readonly int</c> returns <c>ref</c>, <c>readonly</c>, <c>int</c>.</example>
        private List<SyntaxNodeOrToken> GetParts()
        {
            List<SyntaxNodeOrToken> parts = [];

            foreach (SyntaxToken modifier in node.Modifiers)
            {
                parts.Add(modifier);
            }

            parts.Add(node.Type);

            return parts;
        }
    }

    extension(FunctionPointerParameterSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this function pointer parameter's own parts to the separators of Roslyn's
        /// default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// ref  readonly  int
        /// // After:
        /// ref readonly int
        /// ]]></code></example>
        internal (FunctionPointerParameterSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this function pointer parameter's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ => null
            };
    }
}
