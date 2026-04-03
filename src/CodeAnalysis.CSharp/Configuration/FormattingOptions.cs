namespace AndreiShenets.CodeAnalysis.CSharp.Configuration;

public sealed record FormattingOptions
{
    public const string MaxLineLengthOptionName = "max_line_length";
    public const string IndentStyleOptionName = "indent_style";
    public const string IndentSizeOptionName = "indent_size";
    public const string EndOfLineOptionName = "end_of_line";

    public const int DefaultMaxLineLength = 120;
    public const IndentStyle DefaultIndentStyle = IndentStyle.Space;
    public const int DefaultIndentSize = 4;

    public int MaxLineLength { get; } = DefaultMaxLineLength;

    public IndentStyle IndentStyle { get; } = DefaultIndentStyle;

    public int IndentSize { get; } = DefaultIndentSize;

    public string? LineEnding { get; }

    public string SingleIndentation { get; }

    public FormattingOptions(int maxLineLength, IndentStyle indentStyle, int indentSize, string? lineEnding)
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
