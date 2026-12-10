using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AndreiShenets.CodeAnalysis.CSharp.Configuration;

internal static class FormattingOptionsBinder
{
    internal static FormattingOptions ToFormattingOptions(this AnalyzerConfigOptions options) =>
        new(
            maxLineLength:
                GetPositiveUintOrDefault(
                    options,
                    FormattingOptions.MaxLineLengthOptionName,
                    FormattingOptions.DefaultMaxLineLength
                ),
            indentStyle: GetIndentStyleOrDefault(options),
            indentSize:
                GetPositiveUintOrDefault(
                    options,
                    FormattingOptions.IndentSizeOptionName,
                    FormattingOptions.DefaultIndentSize,
                    FormattingOptions.MaxIndentSize
                ),
            lineEnding: GetLineEnding(options),
            dotnetFormatCompatibility:
                GetBoolOrDefault(
                    options,
                    FormattingOptions.DotnetFormatCompatibilityOptionName,
                    FormattingOptions.DefaultDotnetFormatCompatibility
                )
        );

    /// <summary>Returns <c>null</c> when the setting is omitted or invalid, so the end of the file is not checked.</summary>
    internal static bool? GetInsertFinalNewline(this AnalyzerConfigOptions options) =>
        TryGetTrimmedValue(options, FormattingOptions.InsertFinalNewlineOptionName, out string? value)
        && bool.TryParse(value, out bool insertFinalNewline)
            ? insertFinalNewline
            : null;

    /// <summary>Returns <c>false</c> when the setting is omitted or invalid, so trailing whitespace is not checked.</summary>
    internal static bool GetTrimTrailingWhitespace(this AnalyzerConfigOptions options) =>
        TryGetTrimmedValue(options, FormattingOptions.TrimTrailingWhitespaceOptionName, out string? value)
        && bool.TryParse(value, out bool trimTrailingWhitespace)
        && trimTrailingWhitespace;

    private static bool GetBoolOrDefault(AnalyzerConfigOptions options, string optionName, bool defaultValue) =>
        TryGetTrimmedValue(options, optionName, out string? value)
        && bool.TryParse(value, out bool parsedValue)
            ? parsedValue
            : defaultValue;

    private static uint GetPositiveUintOrDefault(
        AnalyzerConfigOptions options,
        string optionName,
        uint defaultValue,
        uint maxValue = uint.MaxValue
    )
    {
        if (!TryGetTrimmedValue(options, optionName, out string? value))
        {
            return defaultValue;
        }

        return
            uint.TryParse(
                value,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out uint parsedValue
            )
            && parsedValue > 0
            && parsedValue <= maxValue
                ? parsedValue
                : defaultValue;
    }

    private static IndentStyle GetIndentStyleOrDefault(AnalyzerConfigOptions options)
    {
        if (!TryGetTrimmedValue(options, FormattingOptions.IndentStyleOptionName, out string? value))
        {
            return FormattingOptions.DefaultIndentStyle;
        }

        string normalizedValue = value.ToLowerInvariant();

        return normalizedValue switch
        {
            "space" => FormattingOptions.DefaultIndentStyle,
            "tab" => IndentStyle.Tab,
            _ => FormattingOptions.DefaultIndentStyle,
        };
    }

    private static EndOfLine GetLineEnding(AnalyzerConfigOptions options)
    {
        if (!TryGetTrimmedValue(options, FormattingOptions.EndOfLineOptionName, out string? value))
        {
            return EndOfLine.Infer;
        }

        string normalizedValue = value.ToLowerInvariant();

        return normalizedValue switch
        {
            "lf" => EndOfLine.Lf,
            "cr" => EndOfLine.Cr,
            "crlf" => EndOfLine.CrLf,
            _ => EndOfLine.Infer,
        };
    }

    private static bool TryGetTrimmedValue(
        AnalyzerConfigOptions options,
        string optionName,
        [NotNullWhen(true)] out string? value
    )
    {
        if (options.TryGetValue(optionName, out string? rawValue)
            && !string.IsNullOrWhiteSpace(rawValue)
        )
        {
            string trimmedValue = rawValue.Trim();

            if (trimmedValue.Length > 0)
            {
                value = trimmedValue;

                return true;
            }
        }

        value = null;

        return false;
    }
}
