using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class AttributeSyntaxExtensions
{
    extension(AttributeSyntax node)
    {
        /// <summary>
        /// Formats the attribute's only owned boundary, between its name and the argument-list opener, as an invocation
        /// does: a whitespace-only break joins with no separator; a comment-protected opener keeps its own line one
        /// level beyond the name's line, with gaps removed. The attribute list places the attribute; the name and the
        /// argument list keep their interiors.
        /// </summary>
        /// <example>At attribute baseline 2 with default options:
        /// <code>
        /// // Before:
        ///         System.Obsolete
        ///             ("x")
        /// // After (Changed = true):
        ///         System.Obsolete("x")
        /// // Before:
        ///         System.Obsolete // keep
        ///         ("x")
        /// // After (Changed = true; the comment keeps the opener on its own line):
        ///         System.Obsolete // keep
        ///             ("x")
        /// </code></example>
        internal (AttributeSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.ArgumentList is not { } argumentList)
            {
                return (node, false);
            }

            SyntaxToken nameEnd = node.Name.GetLastToken();
            SyntaxToken opener = argumentList.OpenParenToken;

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                nameEnd.JoinWhitespaceOnlyBoundary(opener, default, cancellationToken);

            if (joined)
            {
                return (
                    node.ReplaceTokens(
                        [nameEnd, opener],
                        (original, _) =>
                            original == nameEnd
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    ),
                    true
                );
            }

            if (nameEnd.Span.ConnectsOnTheSameLineWith(opener.Span, node.SyntaxTree, cancellationToken))
            {
                return (node, false);
            }

            return node.ReformatBoundaries(
                [node.Name, argumentList],
                BoundaryLayout.Structural(indentationWalker.GetIndentCount(argumentList), breakRequired: false),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>
        /// Predicts whether this attribute will be multiline after formatting: protective trivia keeps a break
        /// between its name and argument list, or either will be multiline. A whitespace-only name / list break
        /// joins. The attribute has no width step of its own. Read-only.
        /// </summary>
        /// <example><c>System.Obsolete</c> / <c>("x")</c> and <c>System.Obsolete("x")</c> return false;
        /// <c>System.Obsolete // keep</c> / <c>("x")</c> returns true.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.ArgumentList is { } argumentList
                ? ((SyntaxNodeOrToken)node.Name).StaysSeparatedFrom(argumentList, cancellationToken)
                    || node.Name.WillBeMultiline(options, indentationWalker, cancellationToken)
                    || argumentList.WillBeMultiline(options, indentationWalker, cancellationToken)
                : node.Name.WillBeMultiline(options, indentationWalker, cancellationToken);
    }

    extension(AttributeSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this attribute's own parts to the separators of Roslyn's default C# formatter.
        /// Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// Obsolete ("x")
        /// // After:
        /// Obsolete("x")
        /// ]]></code></example>
        internal (AttributeSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this attribute's direct parts; <see langword="null"/> keeps
        /// the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Name) => InlineSeparator.None,
                _ => null
            };
    }
}
