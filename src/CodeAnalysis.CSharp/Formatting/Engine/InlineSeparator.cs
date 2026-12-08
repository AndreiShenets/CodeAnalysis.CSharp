using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

/// <summary>The separator an owner requires at an inline gap.</summary>
internal enum InlineSeparator
{
    None,
    Space
}

internal static class InlineSeparatorExtensions
{
    extension(InlineSeparator separator)
    {
        /// <summary>Renders a join separator: one space or nothing.</summary>
        internal SyntaxTriviaList ToTrivia() =>
            separator == InlineSeparator.Space
                ? SyntaxFactory.TriviaList(SyntaxFactory.Space)
                : default;
    }

    extension(SyntaxToken left)
    {
        /// <summary>
        /// Selects the separator that keeps two adjacent tokens lexing as themselves: none when their joined text
        /// lexes as the same token texts as each text alone, otherwise one space so the program's meaning is
        /// unchanged. Comparing texts covers contextual keywords, which the context-free lexer reads as
        /// identifiers, and <c>..</c>, which it reads as two dots.
        /// </summary>
        /// <example><code><![CDATA[
        /// !b, -1, !await x, ..^1  // None
        /// - -x                    // Space: "--x" lexes as "--" "x"
        /// & &x                    // Space: "&&" is one token
        /// .. .5                   // Space: "...5" does not lex as ".." ".5"
        /// ]]></code></example>
        internal InlineSeparator SeparatorKeepingTokens(SyntaxToken right) =>
            LexedTexts(left.Text + right.Text).SequenceEqual(
                LexedTexts(left.Text).Concat(LexedTexts(right.Text))
            )
                ? InlineSeparator.None
                : InlineSeparator.Space;
    }

    private static IEnumerable<string> LexedTexts(string text) =>
        SyntaxFactory.ParseTokens(text)
            .Where(static token => !token.IsKind(SyntaxKind.EndOfFileToken))
            .Select(static token => token.Text);
}
