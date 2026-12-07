using System.Text;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Rules;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Charsets;

// The diagnostic marks the start of the file. The code never changes, only the encoding it is saved in.
public sealed class CharsetTests
{
    private static readonly Encoding Utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    private static readonly Encoding Utf8Bom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);

    [Test]
    public Task Fix_removes_the_bom_for_utf_8() =>
        VerifyAsync(
            """
            class Café;
            """,
            """
            root = true
            [*.cs]
            charset = utf-8
            """,
            reportedCharset: "utf-8",
            encoding: Utf8Bom,
            fixedEncoding: Utf8
        );

    [Test]
    public Task Fix_adds_the_bom_for_utf_8_bom() =>
        VerifyAsync(
            """
            class Café;
            """,
            """
            root = true
            [*.cs]
            charset = UTF-8-BOM
            """,
            reportedCharset: "utf-8-bom",
            encoding: Utf8,
            fixedEncoding: Utf8Bom
        );

    [Test]
    public Task Fix_converts_utf_16() =>
        VerifyAsync(
            """
            class Café;
            """,
            """
            root = true
            [*.cs]
            charset = utf-8
            """,
            reportedCharset: "utf-8",
            encoding: Encoding.Unicode,
            fixedEncoding: Utf8
        );

    [Test]
    public Task Diagnostic_without_a_fix_for_a_legacy_code_page() =>
        VerifyAsync(
            """
            class Café;
            """,
            """
            root = true
            [*.cs]
            charset = utf-8
            """,
            reportedCharset: "utf-8",
            encoding: Encoding.Latin1,
            fixedEncoding: Encoding.Latin1
        );

    [Test]
    public Task No_diagnostic_for_utf_8_without_a_bom() =>
        VerifyAsync(
            """
            class Café;
            """,
            """
            root = true
            [*.cs]
            charset = utf-8
            """,
            reportedCharset: null,
            encoding: Utf8,
            fixedEncoding: Utf8
        );

    [Test]
    public Task No_diagnostic_for_utf_8_bom_with_a_bom() =>
        VerifyAsync(
            """
            class Café;
            """,
            """
            root = true
            [*.cs]
            charset = utf-8-bom
            """,
            reportedCharset: null,
            encoding: Utf8Bom,
            fixedEncoding: Utf8Bom
        );

    [Test]
    public Task No_diagnostic_when_charset_is_not_set() =>
        VerifyAsync(
            """
            class Café;
            """,
            """
            root = true
            [*.cs]
            indent_size = 4
            """,
            reportedCharset: null,
            encoding: Encoding.Unicode,
            fixedEncoding: Encoding.Unicode
        );

    [Test]
    public Task No_diagnostic_for_other_charsets() =>
        VerifyAsync(
            """
            class Café;
            """,
            """
            root = true
            [*.cs]
            charset = latin1
            """,
            reportedCharset: null,
            encoding: Utf8Bom,
            fixedEncoding: Utf8Bom
        );

    [Test]
    public Task No_diagnostic_in_generated_code() =>
        VerifyAsync(
            """
            class Café;
            """,
            """
            root = true
            [*.cs]
            charset = utf-8
            generated_code = true
            """,
            reportedCharset: null,
            encoding: Utf8Bom,
            fixedEncoding: Utf8Bom
        );

    private static Task VerifyAsync(
        string code,
        string editorConfig,
        string? reportedCharset,
        Encoding encoding,
        Encoding fixedEncoding
    )
    {
        CSharpCodeFixTest<CharsetAnalyzer, CharsetFixProvider, DefaultVerifier> test =
            new()
            {
                ReferenceAssemblies = TestReferenceAssemblies.Net110,
                // The rule reports at the end of the compilation, and a #pragma cannot precede the start of the file.
                CodeFixTestBehaviors = CodeFixTestBehaviors.SkipLocalDiagnosticCheck,
                TestBehaviors = TestBehaviors.SkipSuppressionCheck
            };

        test.TestState
            .Sources
            .Add(SourceText.From(code, encoding));

        test.TestState
            .AnalyzerConfigFiles
            .Add(("/0/.editorconfig", editorConfig));

        test.FixedState
            .Sources
            .Add(SourceText.From(code, fixedEncoding));

        if (reportedCharset is not null)
        {
            DiagnosticResult expected =
                new DiagnosticResult(DiagnosticRules.UnexpectedCharset)
                    .WithSpan(1, 1, 1, 1)
                    .WithArguments(reportedCharset);

            test.TestState
                .ExpectedDiagnostics
                .Add(expected);

            if (Equals(encoding, fixedEncoding))
            {
                test.FixedState
                    .ExpectedDiagnostics
                    .Add(expected);
            }
        }

        return test.RunAsync();
    }
}
