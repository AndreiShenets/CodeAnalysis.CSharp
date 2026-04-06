namespace AndreiShenets.CodeAnalysis.CSharp.Configuration;

internal sealed record FormattingOptions
{
    internal const string MaxLineLengthOptionName = "max_line_length";
    internal const string IndentStyleOptionName = "indent_style";
    internal const string IndentSizeOptionName = "indent_size";
    internal const string EndOfLineOptionName = "end_of_line";

    internal const int DefaultMaxLineLength = 120;
    internal const IndentStyle DefaultIndentStyle = IndentStyle.Space;
    internal const int DefaultIndentSize = 4;

    internal int MaxLineLength { get; } = DefaultMaxLineLength;

    internal IndentStyle IndentStyle { get; } = DefaultIndentStyle;

    internal int IndentSize { get; } = DefaultIndentSize;

    internal string? LineEnding { get; }

    internal string SingleIndentation { get; }

    internal FormattingOptions(int maxLineLength, IndentStyle indentStyle, int indentSize, string? lineEnding)
    {
        MaxLineLength = maxLineLength;
        IndentStyle = indentStyle;
        IndentSize = indentSize;
        LineEnding = lineEnding;

        SingleIndentation =
            indentStyle == IndentStyle.Tab
                ? "\t"
                : new string(' ', indentSize);
    }
}
