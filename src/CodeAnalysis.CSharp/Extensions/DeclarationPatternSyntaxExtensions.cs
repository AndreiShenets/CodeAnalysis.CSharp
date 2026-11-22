using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class DeclarationPatternSyntaxExtensions
{
    extension(DeclarationPatternSyntax node)
    {
        /// <summary>
        /// Joins a whitespace-only break between the operator and its operand with one space; protective trivia keeps
        /// the operand on its own line at the declaration pattern's baseline + 1 with structural gaps removed. No
        /// width-driven break is selected. The containing owner places the node; both parts keep their interiors.
        /// </summary>
        /// <example>At baseline 2 with default options:
        /// <code>
        /// // Before:
        ///         bool a = o is int
        ///             k;
        /// // After (Changed = true):
        ///         bool a = o is int k;
        /// // Before:
        ///         return o is string // keep
        ///         s;
        /// // After (Changed = true; the comment protects the separation):
        ///         return o is string // keep
        ///             s;
        /// </code></example>
        internal (DeclarationPatternSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatUnaryOperandBoundary(
                static current => (current.Type, current.Designation),
                InlineSeparator.Space,
                indentationWalker.GetIndentCount(node),
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Predicts whether this declaration pattern will be multiline after formatting: protective trivia keeps its
        /// operand separated, or the operand will be multiline through its own formatting. A whitespace-only break
        /// joins.
        /// </summary>
        /// <example>A whitespace-separated break: false. A comment-protected break: true.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            ((SyntaxNodeOrToken)node.Type).StaysSeparatedFrom(node.Designation, cancellationToken)
            || node.Type.WillBeMultiline(options, indentationWalker, cancellationToken)
            || node.Designation.WillBeMultiline(options, indentationWalker, cancellationToken);
    }

    extension(DeclarationPatternSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this declaration pattern's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// int  k
        /// // After:
        /// int k
        /// ]]></code></example>
        internal (DeclarationPatternSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this declaration pattern's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Type) => InlineSeparator.Space,
                _ => null
            };
    }
}
