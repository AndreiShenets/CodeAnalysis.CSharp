using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SourceTextExtensions
{
    extension(SourceText text)
    {
        internal (uint Width, int ContentStart) MeasureLeadingIndentation(TextSpan span, uint indentSize)
        {
            uint width = 0;
            int position = span.Start;

            // Return the stopping position so callers retain ownership of trailing-comment decisions.
            // Tabs have fixed visual width; do not round irregular prefixes to structural levels.
            while (position < span.End && text[position] is ' ' or '\t')
            {
                width += text[position] == '\t' ? indentSize : 1;
                position++;
            }

            return (width, position);
        }
    }
}
