namespace AndreiShenets.CodeAnalysis.CSharp.Configuration;

internal sealed record FormattingOptions
{
    internal const string MaxLineLengthOptionName = "max_line_length";
    internal const string IndentStyleOptionName = "indent_style";
    internal const string IndentSizeOptionName = "indent_size";
    internal const string EndOfLineOptionName = "end_of_line";

    internal const uint DefaultMaxLineLength = 120;
    internal const IndentStyle DefaultIndentStyle = IndentStyle.Space;
    internal const uint DefaultIndentSize = 4;
    internal const uint MaxIndentSize = 16;

    internal uint MaxLineLength { get; } = DefaultMaxLineLength;

    internal IndentStyle IndentStyle { get; } = DefaultIndentStyle;

    internal uint IndentSize { get; } = DefaultIndentSize;

    internal EndOfLine LineEnding { get; }

    internal FormattingOptions(uint maxLineLength, IndentStyle indentStyle, uint indentSize, EndOfLine lineEnding)
    {
        MaxLineLength = maxLineLength;
        IndentStyle = indentStyle;
        IndentSize = indentSize;
        LineEnding = lineEnding;
    }

    /// <summary>
    /// Returns these options without a line length limit, for predictions that ignore width: width reductions
    /// are their owners' later steps.
    /// </summary>
    /// <example>With max_line_length = 30, a header part predicted with these options counts only its structural
    /// breaks, not a line that would exceed 30 columns.</example>
    internal FormattingOptions WithoutLineLimit() => new(uint.MaxValue, IndentStyle, IndentSize, LineEnding);
}
