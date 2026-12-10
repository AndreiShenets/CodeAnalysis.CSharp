using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis.Diagnostics;
using NSubstitute;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Configuration;

public sealed class FormattingOptionsBinderTests
{
    [Test]
    public async Task Missing_options_use_defaults()
    {
        FormattingOptions options = CreateOptions().ToFormattingOptions();

        await Assert.That(options.MaxLineLength).IsEqualTo(120u);
        await Assert.That(options.IndentSize).IsEqualTo(4u);

        await Assert.That(options.IndentStyle)
            .IsEqualTo(IndentStyle.Space);

        await Assert.That(options.LineEnding)
            .IsEqualTo(EndOfLine.Infer);

        await Assert.That(options.DotnetFormatCompatibility)
            .IsTrue();
    }

    [Test]
    public async Task Valid_options_override_defaults_independently()
    {
        FormattingOptions options =
            CreateOptions(
                ("max_line_length", "80"),
                ("indent_size", "2"),
                ("indent_style", "tab"),
                ("end_of_line", "crlf"),
                ("asca_dotnet_format_compatibility", "false")
            )
            .ToFormattingOptions();

        await Assert.That(options.MaxLineLength).IsEqualTo(80u);
        await Assert.That(options.IndentSize).IsEqualTo(2u);

        await Assert.That(options.IndentStyle)
            .IsEqualTo(IndentStyle.Tab);

        await Assert.That(options.LineEnding)
            .IsEqualTo(EndOfLine.CrLf);

        await Assert.That(options.DotnetFormatCompatibility)
            .IsFalse();
    }

    [Test]
    public async Task Values_are_trimmed_and_named_values_are_case_insensitive()
    {
        FormattingOptions options =
            CreateOptions(
                ("max_line_length", " 80 "),
                ("indent_size", " 2 "),
                ("indent_style", " TaB "),
                ("end_of_line", " CrLf "),
                ("asca_dotnet_format_compatibility", " FaLsE ")
            )
            .ToFormattingOptions();

        await Assert.That(options.MaxLineLength).IsEqualTo(80u);
        await Assert.That(options.IndentSize).IsEqualTo(2u);

        await Assert.That(options.IndentStyle)
            .IsEqualTo(IndentStyle.Tab);

        await Assert.That(options.LineEnding)
            .IsEqualTo(EndOfLine.CrLf);

        await Assert.That(options.DotnetFormatCompatibility)
            .IsFalse();
    }

    [Test]
    public async Task Numeric_options_accept_one()
    {
        FormattingOptions options =
            CreateOptions(
                ("max_line_length", "1"),
                ("indent_size", "1")
            )
            .ToFormattingOptions();

        await Assert.That(options.MaxLineLength).IsEqualTo(1u);
        await Assert.That(options.IndentSize).IsEqualTo(1u);
    }

    [Test]
    public async Task Max_line_length_accepts_uint_max_value()
    {
        FormattingOptions options = CreateOptions(("max_line_length", "4294967295")).ToFormattingOptions();

        await Assert.That(options.MaxLineLength)
            .IsEqualTo(uint.MaxValue);
    }

    [Test]
    public async Task Indent_size_accepts_sixteen()
    {
        FormattingOptions options = CreateOptions(("indent_size", "16")).ToFormattingOptions();

        await Assert.That(options.IndentSize).IsEqualTo(16u);
    }

    [Test]
    public async Task Indent_size_above_sixteen_uses_default()
    {
        FormattingOptions options = CreateOptions(("indent_size", "17")).ToFormattingOptions();

        await Assert.That(options.IndentSize).IsEqualTo(4u);
    }

    [Test]
    public async Task Indent_size_uint_max_value_uses_default()
    {
        FormattingOptions options = CreateOptions(("indent_size", "4294967295")).ToFormattingOptions();

        await Assert.That(options.IndentSize).IsEqualTo(4u);
    }

    [Test]
    public Task Empty_numeric_options_use_defaults() => VerifyNumericDefaultsAsync("");

    [Test]
    public Task Whitespace_only_numeric_options_use_defaults() => VerifyNumericDefaultsAsync("   ");

    [Test]
    public Task Zero_numeric_options_use_defaults() => VerifyNumericDefaultsAsync("0");

    [Test]
    public Task Negative_numeric_options_use_defaults() => VerifyNumericDefaultsAsync("-1");

    [Test]
    public Task Nonnumeric_options_use_defaults() => VerifyNumericDefaultsAsync("invalid");

    [Test]
    public Task Fractional_numeric_options_use_defaults() => VerifyNumericDefaultsAsync("1.5");

    [Test]
    public Task Unset_numeric_options_use_defaults() => VerifyNumericDefaultsAsync("unset");

    [Test]
    public Task Numeric_options_above_uint_max_value_use_defaults() => VerifyNumericDefaultsAsync("4294967296");

    [Test]
    public Task Very_large_numeric_options_use_defaults() => VerifyNumericDefaultsAsync("99999999999999999999");

    [Test]
    public async Task Invalid_indent_size_preserves_other_valid_options()
    {
        FormattingOptions options =
            CreateOptions(
                ("max_line_length", "80"),
                ("indent_size", "tab"),
                ("indent_style", "tab"),
                ("end_of_line", "lf")
            )
            .ToFormattingOptions();

        await Assert.That(options.MaxLineLength).IsEqualTo(80u);
        await Assert.That(options.IndentSize).IsEqualTo(4u);

        await Assert.That(options.IndentStyle)
            .IsEqualTo(IndentStyle.Tab);

        await Assert.That(options.LineEnding)
            .IsEqualTo(EndOfLine.Lf);
    }

    [Test]
    public async Task Invalid_max_line_length_preserves_other_valid_options()
    {
        FormattingOptions options =
            CreateOptions(
                ("max_line_length", "0"),
                ("indent_size", "2"),
                ("indent_style", "tab"),
                ("end_of_line", "cr")
            )
            .ToFormattingOptions();

        await Assert.That(options.MaxLineLength).IsEqualTo(120u);
        await Assert.That(options.IndentSize).IsEqualTo(2u);

        await Assert.That(options.IndentStyle)
            .IsEqualTo(IndentStyle.Tab);

        await Assert.That(options.LineEnding)
            .IsEqualTo(EndOfLine.Cr);
    }

    [Test]
    public Task Space_indent_style_is_case_insensitive() => VerifyIndentStyleAsync(" SpAcE ", IndentStyle.Space);

    [Test]
    public Task Invalid_indent_style_uses_default() => VerifyIndentStyleAsync("invalid", IndentStyle.Space);

    [Test]
    public Task Unset_indent_style_uses_default() => VerifyIndentStyleAsync("unset", IndentStyle.Space);

    [Test]
    public Task Empty_indent_style_uses_default() => VerifyIndentStyleAsync("", IndentStyle.Space);

    [Test]
    public Task Whitespace_only_indent_style_uses_default() => VerifyIndentStyleAsync("   ", IndentStyle.Space);

    [Test]
    public Task Lf_line_ending_is_case_insensitive() => VerifyLineEndingAsync(" LF ", EndOfLine.Lf);

    [Test]
    public Task Cr_line_ending_is_case_insensitive() => VerifyLineEndingAsync(" CR ", EndOfLine.Cr);

    [Test]
    public Task Invalid_line_ending_leaves_inference_enabled() => VerifyLineEndingAsync("invalid", EndOfLine.Infer);

    [Test]
    public Task Unset_line_ending_leaves_inference_enabled() => VerifyLineEndingAsync("unset", EndOfLine.Infer);

    [Test]
    public Task Empty_line_ending_leaves_inference_enabled() => VerifyLineEndingAsync("", EndOfLine.Infer);

    [Test]
    public Task Whitespace_only_line_ending_leaves_inference_enabled() => VerifyLineEndingAsync("   ", EndOfLine.Infer);

    [Test]
    public Task Invalid_dotnet_format_compatibility_uses_default() =>
        VerifyDotnetFormatCompatibilityAsync("invalid", expected: true);

    [Test]
    public Task Empty_dotnet_format_compatibility_uses_default() =>
        VerifyDotnetFormatCompatibilityAsync("", expected: true);

    [Test]
    public Task Whitespace_only_dotnet_format_compatibility_uses_default() =>
        VerifyDotnetFormatCompatibilityAsync("   ", expected: true);

    private static async Task VerifyDotnetFormatCompatibilityAsync(string value, bool expected)
    {
        FormattingOptions options =
            CreateOptions(("asca_dotnet_format_compatibility", value))
                .ToFormattingOptions();

        await Assert.That(options.DotnetFormatCompatibility)
            .IsEqualTo(expected);
    }

    private static async Task VerifyNumericDefaultsAsync(string value)
    {
        FormattingOptions options =
            CreateOptions(
                ("max_line_length", value),
                ("indent_size", value)
            )
            .ToFormattingOptions();

        await Assert.That(options.MaxLineLength).IsEqualTo(120u);
        await Assert.That(options.IndentSize).IsEqualTo(4u);
    }

    private static async Task VerifyIndentStyleAsync(string value, IndentStyle expected)
    {
        FormattingOptions options = CreateOptions(("indent_style", value)).ToFormattingOptions();

        await Assert.That(options.IndentStyle)
            .IsEqualTo(expected);
    }

    private static async Task VerifyLineEndingAsync(string value, EndOfLine expected)
    {
        FormattingOptions options = CreateOptions(("end_of_line", value)).ToFormattingOptions();

        await Assert.That(options.LineEnding)
            .IsEqualTo(expected);
    }

    private static AnalyzerConfigOptions CreateOptions(params (string Key, string Value)[] values)
    {
        AnalyzerConfigOptions options = Substitute.For<AnalyzerConfigOptions>();

        foreach ((string key, string value) in values)
        {
            options
                .TryGetValue(key, out Arg.Any<string?>())
                .Returns(
                    call =>
                    {
                        call[1] = value;

                        return true;
                    }
                );
        }

        return options;
    }
}
