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
        /// <summary>Returns the index of the first line break, or -1.</summary>
        internal int IndexOfLineBreak() => text.IndexOfAny(LineBreakCharacters);

        /// <summary>
        /// Returns the leading whitespace of the last line: a raw-string closer's indentation.
        /// </summary>
        /// <example><c>"""⏎    a⏎    """</c> returns four spaces.</example>
        internal string GetLastLineIndentation()
        {
            int start = text.LastIndexOfAny(LineBreakCharacters) + 1;
            int end = start;

            while (end < text.Length && IsIndentationCharacter(text[end]))
            {
                end++;
            }

            return text.Substring(start, end - start);
        }

        /// <summary>
        /// Replaces <paramref name="oldIndentation"/> with <paramref name="newIndentation"/> at each line start
        /// in a raw-string text segment: after every line break, and at the segment start when it begins a line.
        /// Line breaks and the rest of each line stay unchanged. A whitespace-only line ending in this segment
        /// decodes as empty when it is no longer than the old indentation, so it becomes empty; a longer one keeps
        /// its excess. A line continuing past the segment, such as one followed by an interpolation, is content.
        /// Returns null when a content line does not start with the old indentation, which valid raw strings
        /// exclude.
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
        internal string? ReplaceRawStringIndentation(
            bool startsAtLineStart,
            bool continuesPastEnd,
            string oldIndentation,
            string newIndentation,
            CancellationToken cancellationToken
        )
        {
            StringBuilder result = new(text.Length + newIndentation.Length);
            int index = 0;
            bool atLineStart = startsAtLineStart;

            while (index < text.Length || (atLineStart && continuesPastEnd))
            {
                if (atLineStart)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    int lineEnd = index;

                    while (lineEnd < text.Length && !IsLineBreakCharacter(text[lineEnd]))
                    {
                        lineEnd++;
                    }

                    bool endsHere = lineEnd < text.Length || !continuesPastEnd;

                    if (endsHere
                        && IsWhitespaceOnly(text, index, lineEnd)
                        && lineEnd - index <= oldIndentation.Length
                    )
                    {
                        index = lineEnd;
                    }
                    else if (index + oldIndentation.Length <= lineEnd
                        && string.CompareOrdinal(text, index, oldIndentation, 0, oldIndentation.Length) == 0
                    )
                    {
                        _ = result.Append(newIndentation);
                        index += oldIndentation.Length;
                    }
                    else
                    {
                        return null;
                    }

                    atLineStart = false;

                    continue;
                }

                char current = text[index];

                _ = result.Append(current);
                index++;

                if (current == CarriageReturn && index < text.Length && text[index] == LineFeed)
                {
                    _ = result.Append(LineFeed);
                    index++;
                }

                atLineStart = IsLineBreakCharacter(current);
            }

            return result.ToString();
        }
    }

    private static bool IsWhitespaceOnly(string text, int start, int end)
    {
        for (int index = start; index < end; index++)
        {
            if (!IsIndentationCharacter(text[index]))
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
