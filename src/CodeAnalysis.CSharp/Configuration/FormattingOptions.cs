namespace AndreiShenets.CodeAnalysis.CSharp.Configuration;

internal sealed record FormattingOptions
{
    internal const string MaxLineLengthOptionName = "max_line_length";
    internal const string IndentStyleOptionName = "indent_style";
    internal const string IndentSizeOptionName = "indent_size";
    internal const string EndOfLineOptionName = "end_of_line";
    internal const string InsertFinalNewlineOptionName = "insert_final_newline";
    internal const string TrimTrailingWhitespaceOptionName = "trim_trailing_whitespace";
    internal const string DotnetFormatCompatibilityOptionName = "asca_dotnet_format_compatibility";

    internal const uint DefaultMaxLineLength = 120;
    internal const IndentStyle DefaultIndentStyle = IndentStyle.Space;
    internal const uint DefaultIndentSize = 4;
    internal const uint MaxIndentSize = 16;
    internal const bool DefaultDotnetFormatCompatibility = true;

    internal uint MaxLineLength { get; } = DefaultMaxLineLength;

    internal IndentStyle IndentStyle { get; } = DefaultIndentStyle;

    internal uint IndentSize { get; } = DefaultIndentSize;

    internal EndOfLine LineEnding { get; }

    internal bool DotnetFormatCompatibility { get; } = DefaultDotnetFormatCompatibility;

    internal FormattingOptions(
        uint maxLineLength,
        IndentStyle indentStyle,
        uint indentSize,
        EndOfLine lineEnding,
        bool dotnetFormatCompatibility = DefaultDotnetFormatCompatibility
    )
    {
        MaxLineLength = maxLineLength;
        IndentStyle = indentStyle;
        IndentSize = indentSize;
        LineEnding = lineEnding;
        DotnetFormatCompatibility = dotnetFormatCompatibility;
    }
}
