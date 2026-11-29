using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class CaseSwitchLabelSyntaxExtensions
{
    extension(CaseSwitchLabelSyntax node)
    {
        /// <summary>
        /// Places the value and colon like control-flow parentheses, with <c>case</c> as the opener and
        /// <c>:</c> as the closer. A separated value uses the label baseline + 1; a multiline value always
        /// starts below <c>case</c>. A separated or multiline value puts <c>:</c> on its own line at the label
        /// baseline; otherwise a whitespace-only break before <c>:</c> joins back. Inline spacing, authored
        /// breaks after <c>case</c> and protective trivia are preserved; gaps are removed.
        /// </summary>
        /// <remarks>
        /// The containing section places the label start. The value interior remains unchanged for its owner.
        /// <c>case</c> is never wider than one indentation level, so moving the value gains no width.
        /// </remarks>
        /// <example>With label level 3 and default options:
        /// <code>
        /// // Before:
        ///             case 1 +
        ///                     2:
        /// // After (Changed = true; the value interior is unchanged):
        ///             case
        ///                 1 +
        ///                     2
        ///             :
        /// // Before:
        ///             case 1
        ///             :
        /// // After (Changed = true):
        ///             case 1:
        /// </code>
        /// <c>case   1  :</c> is unchanged.
        /// </example>
        internal (CaseSwitchLabelSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);
            bool multilineValue = node.Value.WillBeMultiline(options, indentationWalker, cancellationToken);

            bool valueSeparated =
                multilineValue
                || !node.Keyword.Span.ConnectsOnTheSameLineWith(
                    node.Value.GetFirstToken().Span,
                    node.SyntaxTree,
                    cancellationToken
                );

            (CaseSwitchLabelSyntax result, bool valueChanged) =
                node.ReformatBoundaries(
                    [node.Keyword, node.Value],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: multilineValue),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool colonJoined) =
                valueSeparated
                    ? (result, false)
                    : result.JoinColon(cancellationToken);

            (result, bool colonChanged) =
                result.ReformatBoundaries(
                    [result.Value, result.ColonToken],
                    BoundaryLayout.Structural(indentCount, breakRequired: valueSeparated),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, valueChanged || colonJoined || colonChanged);
        }

        /// <summary>
        /// Joins a whitespace-only break between the value and <c>:</c> with no separator.
        /// Protective trivia leaves the boundary unchanged; the value interior is unchanged.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// case 1
        /// :
        /// // After (Changed = true):
        /// case 1:
        /// </code>
        /// <c>case 1 // keep</c> followed by <c>:</c> is unchanged.
        /// </example>
        private (CaseSwitchLabelSyntax Node, bool Changed) JoinColon(CancellationToken cancellationToken)
        {
            SyntaxToken last = node.Value.GetLastToken();

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                last.JoinWhitespaceOnlyBoundary(node.ColonToken, default, cancellationToken);

            return joined
                ? (
                    node.ReplaceTokens(
                        [last, node.ColonToken],
                        (original, _) =>
                            original == last
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    ),
                    true
                )
                : (node, false);
        }
    }

    extension(CaseSwitchLabelSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this case switch label's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// case  1 :
        /// // After:
        /// case 1:
        /// ]]></code></example>
        internal (CaseSwitchLabelSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this case switch label's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Keyword) => InlineSeparator.Space,
                _ when left.Is(node.Value) => InlineSeparator.None,
                _ => null
            };
    }
}
