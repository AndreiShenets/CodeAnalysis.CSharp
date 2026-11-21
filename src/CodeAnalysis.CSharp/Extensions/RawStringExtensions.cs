using System;
using System.Text;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

/// <summary>
/// Shared raw-string alignment for multiline raw string literals and interpolated raw strings. The compiler
/// removes the closing delimiter's indentation from every content line, so replacing that indentation on the
/// closer and every content line keeps the string's value.
/// </summary>
internal static class RawStringExtensions
{
    private const char CarriageReturn = (char)0x0D;
    private const char LineFeed = (char)0x0A;

    // C# line terminators: CR, LF, next line, line separator, paragraph separator.
    private static readonly char[] LineBreakCharacters = [CarriageReturn, LineFeed, (char)0x85, (char)0x2028, (char)0x2029];

    extension(SyntaxNode node)
    {
        /// <summary>
        /// Returns the closer indentation of a multiline raw string: the opener's level when the opener leads its
        /// line, otherwise one level past the code leading the opener's line.
        /// </summary>
        /// <example>At statement level 2:
        /// <code>
        ///         return """
        ///             a
        ///             """;
        /// </code>
        /// The literal follows <c>return</c>: level 3. Separated below <c>return</c> at level 3, it is also 3.
        /// </example>
        internal string GetRawStringCloserIndentation(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker
        )
        {
            // A part after code on its line inherits that line's baseline.
            uint indentCount = indentationWalker.GetIndentCount(node);

            if (!indentationWalker.IsLeading(node))
            {
                indentCount++;
            }

            return options.GetIndentation(indentCount);
        }
    }

    extension(string text)
    {
        /// <summary>
        /// Returns the leading whitespace of the last line: a raw-string closer's indentation.
        /// </summary>
        /// <example>The last line below starts with four spaces, so the result spans those four characters.
        /// <code>
        /// """
        ///     a
        ///     """
        /// </code>
        /// </example>
        internal ReadOnlySpan<char> GetLastLineIndentation()
        {
            int start = text.LastIndexOfAny(LineBreakCharacters) + 1;
            int end = start;

            while (end < text.Length && IsIndentationCharacter(text[end]))
            {
                end++;
            }

            return text.AsSpan(start, end - start);
        }

        /// <summary>
        /// Replaces <paramref name="oldIndentation"/> with <paramref name="newIndentation"/> at each line start
        /// in a raw-string text segment. Pass the preceding line-break character only when the segment starts
        /// a line, and the following character when the segment ends before another token. A whitespace-only
        /// line no longer than the old indentation decodes as empty and normally becomes empty. Between a bare
        /// CR and a bare LF it keeps the new indentation instead, since an empty line there would join the two
        /// breaks into one CRLF. Returns null when the new indentation is empty there too, or when a content line
        /// does not begin with the old indentation.
        /// </summary>
        /// <example>Old indentation of eight spaces, new of four, segment starting a line:
        /// <code>
        /// // Before:
        ///         first
        ///   (two spaces)
        ///             nested
        ///         """
        /// // After:
        ///     first
        /// (empty)
        ///         nested
        ///     """
        /// </code>
        /// A segment <c>"Name: "</c> that follows an interpolation and does not start a line is unchanged.
        /// </example>
        /// <example>Old indentation of four spaces, new of none; the blank line ends in a bare CR and the next
        /// line starts after a bare LF:
        /// <code>
        /// // Before and after (null, unchanged):
        ///     first(CR)
        ///   (two spaces)(LF)
        ///     last
        ///     """
        /// </code>
        /// With new indentation of two spaces, the blank line keeps those two spaces rather than becoming empty.
        /// </example>
        internal string? ReplaceRawStringIndentation(
            char? precedingLineBreak,
            char? followingCharacter,
            ReadOnlySpan<char> oldIndentation,
            string newIndentation,
            CancellationToken cancellationToken
        )
        {
            ReadOnlySpan<char> source = text.AsSpan();
            StringBuilder? result = null;
            int copyStart = 0;
            int lineStart = 0;
            bool continuesPastEnd = followingCharacter is char next && !IsLineBreakCharacter(next);

            while (lineStart < source.Length || (precedingLineBreak.HasValue && continuesPastEnd))
            {
                cancellationToken.ThrowIfCancellationRequested();

                ReadOnlySpan<char> remaining = source.Slice(lineStart);
                int breakIndex = remaining.IndexOfAny(LineBreakCharacters);
                ReadOnlySpan<char> line = breakIndex < 0 ? remaining : remaining.Slice(0, breakIndex);

                if (precedingLineBreak.HasValue)
                {
                    int removeLength;
                    string replacement;

                    if ((breakIndex >= 0 || !continuesPastEnd)
                        && line.Length <= oldIndentation.Length
                        && IsWhitespaceOnly(line)
                    )
                    {
                        removeLength = line.Length;
                        replacement = string.Empty;
                    }
                    else if (line.StartsWith(oldIndentation))
                    {
                        removeLength = oldIndentation.Length;
                        replacement = newIndentation;
                    }
                    else
                    {
                        return null;
                    }

                    char? nextCharacter = breakIndex >= 0 ? remaining[breakIndex] : followingCharacter;

                    if (removeLength == line.Length
                        && replacement.Length == 0
                        && precedingLineBreak == CarriageReturn
                        && nextCharacter == LineFeed
                    )
                    {
                        if (newIndentation.Length == 0)
                        {
                            return null;
                        }

                        replacement = newIndentation;
                    }

                    if (!line.Slice(0, removeLength).SequenceEqual(replacement.AsSpan()))
                    {
                        result ??= new(text.Length);
                        _ = result.Append(text, copyStart, lineStart - copyStart).Append(replacement);
                        copyStart = lineStart + removeLength;
                    }
                }

                if (breakIndex < 0)
                {
                    break;
                }

                char lineBreak = remaining[breakIndex];

                if (lineBreak == CarriageReturn
                    && breakIndex + 1 < remaining.Length
                    && remaining[breakIndex + 1] == LineFeed
                )
                {
                    breakIndex++;
                    lineBreak = LineFeed;
                }

                precedingLineBreak = lineBreak;
                lineStart += breakIndex + 1;
            }

            return result is null
                ? text
                : result.Append(text, copyStart, text.Length - copyStart).ToString();
        }
    }

    private static bool IsWhitespaceOnly(ReadOnlySpan<char> line)
    {
        foreach (char character in line)
        {
            if (!IsIndentationCharacter(character))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsIndentationCharacter(char character) =>
        char.IsWhiteSpace(character) && !IsLineBreakCharacter(character);

    private static bool IsLineBreakCharacter(char character) =>
        Array.IndexOf(LineBreakCharacters, character) >= 0;
}
