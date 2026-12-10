using System;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Text;
using FormattingOptions = AndreiShenets.CodeAnalysis.CSharp.Configuration.FormattingOptions;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

// False positive IDE0051: The field is used in the string interpolation in the extension blocks
#pragma warning disable IDE0051

public static partial class CSharpTestExtensions
{
    private const string FormattingOptionsEditorConfigFileName = "/0/.editorconfig";

    extension<TAnalyzer>(CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> test)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        public CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> WithMaxLineLength(int maxLineLength)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxLineLength);

            SetFormattingOption(
                test.TestState.AnalyzerConfigFiles,
                FormattingOptions.MaxLineLengthOptionName,
                maxLineLength.ToString(CultureInfo.InvariantCulture)
            );

            return test;
        }

        public CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> WithIndentStyle(string indentStyle)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(indentStyle);

            SetFormattingOption(
                test.TestState.AnalyzerConfigFiles,
                FormattingOptions.IndentStyleOptionName,
                indentStyle
            );

            return test;
        }

        public CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> WithIndentSize(int indentSize)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(indentSize);

            SetFormattingOption(
                test.TestState.AnalyzerConfigFiles,
                FormattingOptions.IndentSizeOptionName,
                indentSize.ToString(CultureInfo.InvariantCulture)
            );

            return test;
        }

        public CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> WithEndOfLine(string endOfLine)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(endOfLine);

            SetFormattingOption(test.TestState.AnalyzerConfigFiles, FormattingOptions.EndOfLineOptionName, endOfLine);

            return test;
        }

        public CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> WithDotnetFormatCompatibility(bool enabled)
        {
            SetFormattingOption(
                test.TestState.AnalyzerConfigFiles,
                FormattingOptions.DotnetFormatCompatibilityOptionName,
                enabled ? "true" : "false"
            );

            return test;
        }
    }

    extension<TAnalyzer, TFix>(CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> test)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TFix : CodeFixProvider, new()
    {
        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> WithMaxLineLength(int maxLineLength)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxLineLength);

            SetFormattingOption(
                test.TestState.AnalyzerConfigFiles,
                FormattingOptions.MaxLineLengthOptionName,
                maxLineLength.ToString(CultureInfo.InvariantCulture)
            );

            return test;
        }

        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> WithIndentStyle(string indentStyle)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(indentStyle);

            SetFormattingOption(
                test.TestState.AnalyzerConfigFiles,
                FormattingOptions.IndentStyleOptionName,
                indentStyle
            );

            return test;
        }

        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> WithIndentSize(int indentSize)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(indentSize);

            SetFormattingOption(
                test.TestState.AnalyzerConfigFiles,
                FormattingOptions.IndentSizeOptionName,
                indentSize.ToString(CultureInfo.InvariantCulture)
            );

            return test;
        }

        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> WithEndOfLine(string endOfLine)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(endOfLine);

            SetFormattingOption(test.TestState.AnalyzerConfigFiles, FormattingOptions.EndOfLineOptionName, endOfLine);

            return test;
        }

        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> WithDotnetFormatCompatibility(bool enabled)
        {
            SetFormattingOption(
                test.TestState.AnalyzerConfigFiles,
                FormattingOptions.DotnetFormatCompatibilityOptionName,
                enabled ? "true" : "false"
            );

            return test;
        }
    }

    private static void SetFormattingOption(SourceFileCollection analyzerConfigFiles, string key, string value)
    {
        for (int index = 0; index < analyzerConfigFiles.Count; index++)
        {
            (string fileName, SourceText content) = analyzerConfigFiles[index];

            if (string.Equals(fileName, FormattingOptionsEditorConfigFileName, StringComparison.Ordinal))
            {
                analyzerConfigFiles[index] =
                    (
                        fileName,
                        SourceText.From(SetEditorConfigOption(content.ToString(), key, value))
                    );

                return;
            }
        }

        analyzerConfigFiles.Add(
            (FormattingOptionsEditorConfigFileName, SourceText.From(CreateEditorConfig(key, value)))
        );
    }

    private static string CreateEditorConfig(string key, string value) =>
        $"""
        root = true
        [*.cs]
        {key} = {value}
        """;

    private static string SetEditorConfigOption(string content, string key, string value)
    {
        string[] lines =
            content.Split(
                ['\r', '\n'],
                StringSplitOptions.RemoveEmptyEntries
            );

        string optionPrefix = key + " = ";

        for (int index = 0; index < lines.Length; index++)
        {
            if (lines[index].StartsWith(optionPrefix, StringComparison.Ordinal))
            {
                lines[index] = optionPrefix + value;

                return string.Join(Environment.NewLine, lines);
            }
        }

        return string.Join(
            Environment.NewLine,
            lines.Append($"{key} = {value}")
        );
    }
}
#pragma warning restore IDE0051
