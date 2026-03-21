namespace AndreiShenets.CodeAnalysis.CSharp.Analyzers.Configuration;

public sealed record FormattingOptions
{
    public const string MaxLineLengthOptionName = "max_line_length";
    public const string IndentStyleOptionName = "indent_style";
    public const string IndentSizeOptionName = "indent_size";
    public const string EndOfLineOptionName = "end_of_line";

    public const int DefaultMaxLineLength = 120;
    public const IndentStyle DefaultIndentStyle = IndentStyle.Space;
    public const int DefaultIndentSize = 4;

    public int MaxLineLength { get; init; } = DefaultMaxLineLength;

    public IndentStyle IndentStyle { get; init; } = DefaultIndentStyle;

    public int IndentSize { get; init; } = DefaultIndentSize;

    public string? LineEnding { get; init; }
}
