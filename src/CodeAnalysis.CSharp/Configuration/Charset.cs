using System.Text;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AndreiShenets.CodeAnalysis.CSharp.Configuration;

/// <summary>The <c>.editorconfig</c> <c>charset</c> values that can be checked: UTF-8 without or with a BOM.</summary>
internal static class Charset
{
    internal const string OptionName = "charset";

    internal const string Utf8 = "utf-8";

    internal const string Utf8Bom = "utf-8-bom";

    /// <summary>Returns the configured charset, or <c>null</c> when it is not set or is not a UTF-8 one.</summary>
    internal static string? GetUtf8Charset(this AnalyzerConfigOptions options) =>
        options.TryGetValue(OptionName, out string? value)
            ? value.Trim().ToLowerInvariant() switch
            {
                Utf8 => Utf8,
                Utf8Bom => Utf8Bom,
                _ => null,
            }
            : null;

    internal static bool Matches(this Encoding encoding, string charset) =>
        encoding.CodePage == Encoding.UTF8.CodePage
        && (encoding.GetPreamble().Length > 0)
            == (charset == Utf8Bom);
}
