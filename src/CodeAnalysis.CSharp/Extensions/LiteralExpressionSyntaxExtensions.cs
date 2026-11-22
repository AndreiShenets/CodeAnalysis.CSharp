using System;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class LiteralExpressionSyntaxExtensions
{
    extension(LiteralExpressionSyntax node)
    {
        /// <summary>
        /// Aligns a multiline raw string (plain or <c>u8</c>) with its opener: the closing <c>"""</c> moves to the
        /// opener's level when the opener leads its line, otherwise to one level past the code leading that line.
        /// Every content line moves with it, so the value, line endings and relative indentation are unchanged.
        /// The opener's placement and exterior trivia belong to the host; other literals stay unchanged.
        /// </summary>
        /// <example>At literal level 2 with default options:
        /// <code>
        /// // Before:
        ///         """
        ///             first
        ///               nested
        ///             """
        /// // After:
        ///         """
        ///         first
        ///           nested
        ///         """
        /// </code>
        /// Before and after (unchanged): <c>"text"</c>, <c>"""text"""</c>.
        /// </example>
        internal (LiteralExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken token = node.Token;

            if (!token.IsKind(SyntaxKind.MultiLineRawStringLiteralToken)
                && !token.IsKind(SyntaxKind.Utf8MultiLineRawStringLiteralToken)
            )
            {
                return (node, false);
            }

            string text = token.Text;
            ReadOnlySpan<char> oldIndentation = text.GetLastLineIndentation();
            string newIndentation = node.GetRawStringCloserIndentation(options, indentationWalker);

            if (oldIndentation.SequenceEqual(newIndentation.AsSpan()))
            {
                return (node, false);
            }

            string? alignedText =
                text.ReplaceRawStringIndentation(
                    precedingLineBreak: null,
                    followingCharacter: null,
                    oldIndentation,
                    newIndentation,
                    cancellationToken
                );

            if (alignedText is null)
            {
                return (node, false);
            }

            // Only the indentation the compiler removes changes, so the decoded value stays the same.
            SyntaxToken aligned =
                SyntaxFactory.Token(
                    token.LeadingTrivia,
                    token.Kind(),
                    alignedText,
                    token.ValueText,
                    token.TrailingTrivia
                );

            return (node.WithToken(aligned), true);
        }
    }

    extension(LiteralExpressionSyntax node)
    {
        /// <summary>
        /// A literal expression owns no inline gaps between its own parts, so spacing leaves it unchanged.
        /// </summary>
        internal (LiteralExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() => (node, false);
    }
}
