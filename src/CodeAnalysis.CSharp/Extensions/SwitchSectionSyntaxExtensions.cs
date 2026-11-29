using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SwitchSectionSyntaxExtensions
{
    extension(SwitchSectionSyntax node)
    {
        /// <summary>
        /// Chops the section: each label starts its own line at the section baseline and each statement, including
        /// a block, its own line one level in. Removes gaps between labels and before the first statement;
        /// adjacent statements need a blank line when either is multiline, and larger authored gaps between
        /// statements are preserved.
        /// </summary>
        /// <remarks>
        /// The containing switch places the section start. Label and statement interiors remain unchanged for
        /// their own owners.
        /// </remarks>
        /// <example>With section level 3 and default options:
        /// <code>
        /// // Before:
        ///             case 1: case 2: {
        ///                     M();
        ///                 } break;
        /// // After (Changed = true):
        ///             case 1:
        ///             case 2:
        ///                 {
        ///                     M();
        ///                 }
        ///
        ///                 break;
        /// </code>
        /// An already chopped <c>default:</c> followed by <c>return;</c> one level in is unchanged.
        /// </example>
        internal (SwitchSectionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            (SwitchSectionSyntax result, bool labelsChanged) =
                node.ReformatBoundaries(
                    node.Labels,
                    BoundaryLayout.Structural(indentCount, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

            if (node.Statements.Count == 0)
            {
                return (result, labelsChanged);
            }

            uint[] statementIndents =
                node.Statements
                    .Select(statement => statement.GetStartIndent(indentationWalker.GetIndentCount(statement)))
                    .ToArray();

            (result, bool firstChanged) =
                result.ReformatBoundaries(
                    new SyntaxNodeOrToken[] { result.Labels.Last(), result.Statements[0] },
                    BoundaryLayout.Structural(statementIndents[0], breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

            bool statementsChanged = false;

            for (int index = 1; index < result.Statements.Count; index++)
            {
                (result, bool placed) =
                    result.ReformatBoundaries(
                        new SyntaxNodeOrToken[] { result.Statements[index - 1], result.Statements[index] },
                        BoundaryLayout.BetweenStatements(statementIndents[index]),
                        options,
                        newLine,
                        cancellationToken
                    );

                (result, bool spaced) =
                    result.EnsureStatementGap(
                        index,
                        node.Statements[index - 1].StaysMultiline(options, indentationWalker, cancellationToken)
                        || node.Statements[index].StaysMultiline(options, indentationWalker, cancellationToken),
                        newLine,
                        cancellationToken
                    );

                statementsChanged |= placed || spaced;
            }

            return (result, labelsChanged || firstChanged || statementsChanged);
        }

        /// <summary>
        /// Adds a blank line before the statement at <paramref name="index"/> when it or the preceding statement
        /// stays multiline (<paramref name="multiline"/>, predicted by the caller on the original section, so a break
        /// a statement's owners will join does not count). Existing gaps, comment attachment, directives and
        /// disabled text are preserved.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        ///                 M();
        ///                 if (a)
        ///                     return;
        /// // After (Changed = true):
        ///                 M();
        ///
        ///                 if (a)
        ///                     return;
        /// </code>
        /// Two adjacent single-line statements are unchanged.
        /// </example>
        private (SwitchSectionSyntax Node, bool Changed) EnsureStatementGap(
            int index,
            bool multiline,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            StatementSyntax previous = node.Statements[index - 1];
            StatementSyntax following = node.Statements[index];

            if (!multiline)
            {
                return (node, false);
            }

            SyntaxToken last = previous.GetLastToken();
            SyntaxToken first = following.GetFirstToken();

            (SyntaxTriviaList trailing, SyntaxTriviaList leading) =
                last.EnsureBoundaryBlankLines(first, newLine, cancellationToken);

            if (trailing.Count == last.TrailingTrivia.Count && leading.Count == first.LeadingTrivia.Count)
            {
                return (node, false);
            }

            SwitchSectionSyntax result =
                node.ReplaceTokens(
                    [last, first],
                    (original, _) =>
                        original == last
                            ? original.WithTrailingTrivia(trailing)
                            : original.WithLeadingTrivia(leading)
                );

            return (result, true);
        }
    }

    extension(SwitchSectionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this switch section's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// case 1:  case 2:  return;
        /// // After:
        /// case 1: case 2: return;
        /// ]]></code></example>
        internal (SwitchSectionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this switch section's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.IsIn(node.Labels) => InlineSeparator.Space,
                _ when left.IsIn(node.Statements) => InlineSeparator.Space,
                _ => null
            };
    }
}
