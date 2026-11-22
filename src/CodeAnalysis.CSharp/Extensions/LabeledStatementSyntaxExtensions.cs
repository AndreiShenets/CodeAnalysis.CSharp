using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class LabeledStatementSyntaxExtensions
{
    extension(LabeledStatementSyntax node)
    {
        /// <summary>
        /// Formats a labeled statement's own boundaries at statement baseline <c>S</c>, whose label the host places at
        /// <c>S - 1</c> (never below 0): a whitespace-only break before <c>:</c> joins with no separator, and a
        /// comment-protected <c>:</c> starts at the label baseline + 1. The labeled statement always starts its own
        /// line at <c>S</c>; a directly labeled statement (<c>a: b:</c>) starts at the label baseline instead.
        /// Placement never depends on the label's width. The statement keeps its interior.
        /// </summary>
        /// <example>At statement baseline 2 with default options:
        /// <code>
        /// // Before:
        ///     done: M(n);
        /// // After (Changed = true):
        ///     done:
        ///         M(n);
        /// // Before:
        ///     a: b: M(n);
        /// // After (Changed = true):
        ///     a:
        ///     b:
        ///         M(n);
        /// </code></example>
        internal (LabeledStatementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint statementIndent = indentationWalker.GetIndentCount(node);
            uint labelIndent = statementIndent.ToLabelIndent();

            (LabeledStatementSyntax result, bool colonChanged) =
                node.ReformatUnaryOperandBoundary(
                    static current => (current.Identifier, current.ColonToken),
                    InlineSeparator.None,
                    labelIndent,
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool statementChanged) =
                result.ReformatBoundaries(
                    [result.ColonToken, result.Statement],
                    BoundaryLayout.Structural(
                        result.Statement is LabeledStatementSyntax ? labelIndent : statementIndent,
                        breakRequired: true
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, colonChanged || statementChanged);
        }
    }

    extension(uint statementIndent)
    {
        /// <summary>
        /// Selects a statement label's level: one level left of its statement, never below 0.
        /// </summary>
        /// <example>Statement level 2: 1. A top-level statement at level 0: 0.</example>
        internal uint ToLabelIndent() =>
            statementIndent == 0
                ? 0
                : statementIndent - 1;
    }

    extension(StatementSyntax statement)
    {
        /// <summary>
        /// Selects where a host places this statement's start at statement level <paramref name="statementIndent"/>: a
        /// labeled statement starts with its label one level left.
        /// </summary>
        /// <example>At level 2: <c>retry:</c> / <c>n++;</c> starts at 1; <c>n++;</c> starts at 2.</example>
        internal uint GetStartIndent(uint statementIndent) =>
            statement is LabeledStatementSyntax
                ? statementIndent.ToLabelIndent()
                : statementIndent;
    }

    extension(LabeledStatementSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this labeled statement's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// done :M(n);
        /// // After:
        /// done: M(n);
        /// ]]></code></example>
        internal (LabeledStatementSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this labeled statement's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.IsIn(node.AttributeLists) => InlineSeparator.Space,
                _ when left.Is(node.Identifier) => InlineSeparator.None,
                _ when left.Is(node.ColonToken) && right.AsNode() is EmptyStatementSyntax => InlineSeparator.None,
                _ when left.Is(node.ColonToken) => InlineSeparator.Space,
                _ => null
            };
    }
}
