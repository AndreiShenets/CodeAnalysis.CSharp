using System.Threading;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SourceTextExtensions
{
    extension(SourceText text)
    {
        /// <summary>Skips spaces and tabs from the supplied span's start, returning the absolute stopping offset.</summary>
        /// <remarks>The span must belong to this text. Stops at any other character or the span's end; does not measure visual width.</remarks>
        /// <example><code>
        /// // Input: the entire source below, starting with two spaces and one tab.
        ///   	/* note */ M();
        /// // Result: 3, the comment's slash. An all-whitespace span returns span.End.
        /// </code></example>
        internal int SkipLeadingWhitespace(TextSpan span, CancellationToken cancellationToken = default)
        {
            int position = span.Start;

            while (position < span.End && text[position] is ' ' or '\t')
            {
                cancellationToken.ThrowIfCancellationRequested();
                position++;
            }

            return position;
        }

        /// <summary>Measures spaces and fixed-width tabs from the span's start, returning visual width and the stopping text offset.</summary>
        /// <remarks>The caller selects the prefix span and handles comments or line endings at the stopping offset; this does not resolve structural indentation levels.</remarks>
        /// <example><code>
        /// // Input: the entire source below, starting with two spaces and one tab; indentSize = 4.
        ///   	/* note */ M();
        /// // Result: (Width: 6, ContentStart: 3), stopping at the comment's slash.
        /// // ContentStart is an absolute text offset, not a visual column or a code-token position.
        /// </code></example>
        internal (uint Width, int ContentStart) MeasureLeadingIndentation(TextSpan span, uint indentSize)
        {
            int contentStart = text.SkipLeadingWhitespace(span);
            uint width = 0;

            // Tabs have fixed visual width; do not round irregular prefixes to structural levels.
            for (int position = span.Start; position < contentStart; position++)
            {
                width += text[position] == '\t' ? indentSize : 1;
            }

            return (width, contentStart);
        }
    }
}
