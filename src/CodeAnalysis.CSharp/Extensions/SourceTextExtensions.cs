using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SourceTextExtensions
{
    extension(SourceText text)
    {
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
            uint width = 0;
            int position = span.Start;

            // Return the stopping position so callers retain ownership of trailing-comment decisions.
            // Tabs have fixed visual width; do not round irregular prefixes to structural levels.
            while (
                position < span.End
                && text[position] is ' ' or '\t'
            )
            {
                width += text[position] == '\t' ? indentSize : 1;
                position++;
            }

            return (width, position);
        }
    }
}
