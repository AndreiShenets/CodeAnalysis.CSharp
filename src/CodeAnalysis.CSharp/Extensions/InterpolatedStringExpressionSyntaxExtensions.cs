using System;
using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class InterpolatedStringExpressionSyntaxExtensions
{
    extension(InterpolatedStringExpressionSyntax node)
    {
        /// <summary>
        /// Aligns a multiline interpolated raw string with its opener, as for plain raw strings: the closing
        /// <c>"""</c> moves to the opener's level when the opener leads its line, otherwise to one level past the
        /// code leading that line. Text lines move with it, keeping the value; with a column-zero closer, a first
        /// line starting with an interpolation gets new indentation text before it. Lines starting inside an
        /// interpolation, and interpolation interiors, belong to Interpolation. Other strings stay unchanged.
        /// </summary>
        /// <example>At string level 2 with default options:
        /// <code>
        /// // Before:
        ///         $"""
        ///             Name: {name}
        ///               Count: {count}
        ///             """
        /// // After:
        ///         $"""
        ///         Name: {name}
        ///           Count: {count}
        ///         """
        /// </code>
        /// Before and after (unchanged): <c>$"Name: {name}"</c>, <c>$"""Name: {name}"""</c>.
        /// </example>
        internal (InterpolatedStringExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            if (!node.StringStartToken.IsKind(SyntaxKind.InterpolatedMultiLineRawStringStartToken))
            {
                return (node, false);
            }

            SyntaxToken end = node.StringEndToken;
            string startText = node.StringStartToken.Text;
            string endText = end.Text;
            ReadOnlySpan<char> oldIndentation = endText.GetLastLineIndentation();
            string newIndentation = node.GetRawStringCloserIndentation(options, indentationWalker);

            if (oldIndentation.SequenceEqual(newIndentation.AsSpan()))
            {
                return (node, false);
            }

            // An empty string has no content segments; its end token still holds the closer's indentation.
            SyntaxList<InterpolatedStringContentSyntax> contents = node.Contents;

            // Only an unindented closer lets the first line start with an interpolation; indentation text is
            // inserted before it below.
            bool indentsFirstInterpolation = contents.Count > 0 && contents[0] is InterpolationSyntax;

            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            for (int index = 0; index < contents.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (contents[index] is not InterpolatedStringTextSyntax { TextToken: var textToken })
                {
                    continue;
                }

                // The start and end tokens hold the delimiter breaks. Between text segments, '{' starts a hole.
                string originalText = textToken.Text;

                string? text =
                    originalText.ReplaceRawStringIndentation(
                        precedingLineBreak: index == 0 ? startText[startText.Length - 1] : null,
                        followingCharacter: index + 1 < contents.Count ? '{' : endText[0],
                        oldIndentation,
                        newIndentation,
                        cancellationToken
                    );

                if (text is null)
                {
                    return (node, false);
                }

                if (ReferenceEquals(text, originalText))
                {
                    continue;
                }

                // Only the indentation the compiler removes changes, so the decoded value stays the same.
                replacements[textToken] =
                    SyntaxFactory.Token(
                        textToken.LeadingTrivia,
                        SyntaxKind.InterpolatedStringTextToken,
                        text,
                        textToken.ValueText,
                        textToken.TrailingTrivia
                    );
            }

            string? alignedEndText =
                endText.ReplaceRawStringIndentation(
                    precedingLineBreak: null,
                    followingCharacter: null,
                    oldIndentation,
                    newIndentation,
                    cancellationToken
                );

            if (alignedEndText is null)
            {
                return (node, false);
            }

            // The end token's value is its own text.
            replacements[end] =
                SyntaxFactory.Token(
                    end.LeadingTrivia,
                    SyntaxKind.InterpolatedRawStringEndToken,
                    alignedEndText,
                    alignedEndText,
                    end.TrailingTrivia
                );

            InterpolatedStringExpressionSyntax result =
                node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]);

            if (indentsFirstInterpolation)
            {
                // The compiler removes this indentation, so the new text adds nothing to the value.
                InterpolatedStringTextSyntax indentation =
                    SyntaxFactory.InterpolatedStringText(
                        SyntaxFactory.Token(
                            default,
                            SyntaxKind.InterpolatedStringTextToken,
                            newIndentation,
                            string.Empty,
                            default
                        )
                    );

                result = result.WithContents(result.Contents.Insert(0, indentation));
            }

            return (result, true);
        }
    }

    extension(InterpolatedStringExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this interpolated string expression's own parts to the separators of Roslyn's
        /// default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before and after (unchanged: the spaces are literal text, not gaps):
        /// $" {n,5:D2}   {n} "
        /// ]]></code></example>
        internal (InterpolatedStringExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this interpolated string expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.StringStartToken) => InlineSeparator.None,
                _ when left.IsIn(node.Contents) => InlineSeparator.None,
                _ => null
            };
    }
}
