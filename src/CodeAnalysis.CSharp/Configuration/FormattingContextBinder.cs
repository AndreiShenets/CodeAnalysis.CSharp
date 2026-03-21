using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CodeAnalysis.CSharp.Configuration;

public static class FormattingContextBinder
{
    public static FormattingContext Bind(AnalyzerConfigOptions options) =>
        new()
        {
            MaxLineLength = GetPositiveIntOrDefault(options, FormattingContext.MaxLineLengthOptionName, FormattingContext.DefaultMaxLineLength),
            IndentStyle = GetIndentStyleOrDefault(options),
            IndentSize = GetPositiveIntOrDefault(options, FormattingContext.IndentSizeOptionName, FormattingContext.DefaultIndentSize),
            LineEnding = GetLineEnding(options)
        };

    private static int GetPositiveIntOrDefault(AnalyzerConfigOptions options, string optionName, int defaultValue)
    {
        if (!TryGetTrimmedValue(options, optionName, out string? value))
        {
            return defaultValue;
        }

        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedValue) && parsedValue > 0
            ? parsedValue
            : defaultValue;
    }

    private static IndentStyle GetIndentStyleOrDefault(AnalyzerConfigOptions options)
    {
        if (!TryGetTrimmedValue(options, FormattingContext.IndentStyleOptionName, out string? value))
        {
            return FormattingContext.DefaultIndentStyle;
        }

        string normalizedValue = value.ToLowerInvariant();

        return normalizedValue switch
        {
            "space" => FormattingContext.DefaultIndentStyle,
            "tab" => IndentStyle.Tab,
            _ => FormattingContext.DefaultIndentStyle,
        };
    }

    private static string? GetLineEnding(AnalyzerConfigOptions options)
    {
        if (!TryGetTrimmedValue(options, FormattingContext.EndOfLineOptionName, out string? value))
        {
            return null;
        }

        string normalizedValue = value.ToLowerInvariant();

        return normalizedValue switch
        {
            "lf" => "lf",
            "cr" => "cr",
            "crlf" => "crlf",
            _ => null,
        };
    }

    private static bool TryGetTrimmedValue(AnalyzerConfigOptions options, string optionName, [NotNullWhen(true)] out string? value)
    {
        if (options.TryGetValue(optionName, out string? rawValue) && !string.IsNullOrWhiteSpace(rawValue))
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
