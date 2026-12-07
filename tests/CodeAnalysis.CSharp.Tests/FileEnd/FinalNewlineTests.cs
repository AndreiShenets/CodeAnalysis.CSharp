using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.UsingDirectives;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.FileEnd;

// An empty marker at the end of the file shows where a newline is missing; other markers cover the removed text.
public sealed class FinalNewlineTests
{
    [Test]
    public Task Fix_adds_a_missing_final_newline() =>
        new UsingDirectiveVerifier<FinalNewlineAnalyzer, FinalNewlineFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                insert_final_newline = true
                """
        }
            .VerifyFixAsync(
                """
                class C
                {
                }↓↑
                """,
                """
                class C
                {
                }

                """
            );

    [Test]
    public Task Fix_adds_a_missing_final_newline_after_a_comment() =>
        new UsingDirectiveVerifier<FinalNewlineAnalyzer, FinalNewlineFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                insert_final_newline = true
                """
        }
            .VerifyFixAsync(
                """
                class C;
                // Done.↓↑
                """,
                """
                class C;
                // Done.

                """
            );

    [Test]
    public Task Fix_adds_a_missing_final_newline_after_a_directive() =>
        new UsingDirectiveVerifier<FinalNewlineAnalyzer, FinalNewlineFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                insert_final_newline = true
                """
        }
            .VerifyFixAsync(
                """
                #region Types
                class C;
                #endregion↓↑
                """,
                """
                #region Types
                class C;
                #endregion

                """
            );

#pragma warning disable ASCA0001
    [Test]
    public Task Fix_adds_the_configured_line_ending() =>
        new UsingDirectiveVerifier<FinalNewlineAnalyzer, FinalNewlineFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                insert_final_newline = true
                end_of_line = crlf
                """
        }
            .VerifyFixAsync(
                "class C\n" +
                "{\n" +
                "}↓↑",
                "class C\n" +
                "{\n" +
                "}\r\n"
            );
#pragma warning restore ASCA0001

#pragma warning disable ASCA0001
    [Test]
    public Task Fix_adds_the_inferred_line_ending() =>
        new UsingDirectiveVerifier<FinalNewlineAnalyzer, FinalNewlineFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                insert_final_newline = true
                """
        }
            .VerifyFixAsync(
                "class C\r\n" +
                "{\r\n" +
                "}↓↑",
                "class C\r\n" +
                "{\r\n" +
                "}\r\n"
            );
#pragma warning restore ASCA0001

#pragma warning disable ASCA0001
    [Test]
    public Task Fix_removes_a_whitespace_only_last_line() =>
        new UsingDirectiveVerifier<FinalNewlineAnalyzer, FinalNewlineFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                insert_final_newline = true
                """
        }
            .VerifyFixAsync(
                "class C;\n" +
                "↓    ↑",
                "class C;\n"
            );
#pragma warning restore ASCA0001

    [Test]
    public Task Fix_removes_the_final_newline() =>
        new UsingDirectiveVerifier<FinalNewlineAnalyzer, FinalNewlineFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                insert_final_newline = false
                """
        }
            .VerifyFixAsync(
                """
                class C;↓
                ↑
                """,
                """
                class C;
                """
            );

#pragma warning disable ASCA0001
    [Test]
    public Task Fix_removes_all_final_newlines_and_blank_lines() =>
        new UsingDirectiveVerifier<FinalNewlineAnalyzer, FinalNewlineFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                insert_final_newline = false
                """
        }
            .VerifyFixAsync(
                "class C;↓\r\n" +
                "    \r\n" +
                "\r\n↑",
                "class C;"
            );
#pragma warning restore ASCA0001

    [Test]
    public Task No_diagnostic_when_a_required_final_newline_is_present() =>
        new UsingDirectiveVerifier<FinalNewlineAnalyzer, FinalNewlineFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                insert_final_newline = true
                """
        }
            .VerifyNoDiagnosticAsync(
                """
                class C;

                """
            );

    [Test]
    public Task No_diagnostic_for_extra_final_newlines() =>
        new UsingDirectiveVerifier<FinalNewlineAnalyzer, FinalNewlineFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                insert_final_newline = true
                """
        }
            .VerifyNoDiagnosticAsync(
                """
                class C;



                """
            );

    [Test]
    public Task No_diagnostic_when_an_unwanted_final_newline_is_absent() =>
        new UsingDirectiveVerifier<FinalNewlineAnalyzer, FinalNewlineFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                insert_final_newline = false
                """
        }
            .VerifyNoDiagnosticAsync(
                """
                class C;
                """
            );

    [Test]
    public Task No_diagnostic_for_a_missing_final_newline_without_the_setting() =>
        new UsingDirectiveVerifier<FinalNewlineAnalyzer, FinalNewlineFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                end_of_line = lf
                """
        }
            .VerifyNoDiagnosticAsync(
                """
                class C;
                """
            );

    [Test]
    public Task No_diagnostic_for_a_final_newline_without_the_setting() =>
        new UsingDirectiveVerifier<FinalNewlineAnalyzer, FinalNewlineFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                end_of_line = lf
                """
        }
            .VerifyNoDiagnosticAsync(
                """
                class C;

                """
            );

    [Test]
    public Task No_diagnostic_with_an_invalid_setting() =>
        new UsingDirectiveVerifier<FinalNewlineAnalyzer, FinalNewlineFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                insert_final_newline = unset
                """
        }
            .VerifyNoDiagnosticAsync(
                """
                class C;
                """
            );

    [Test]
    public Task No_diagnostic_in_generated_code() =>
        new UsingDirectiveVerifier<FinalNewlineAnalyzer, FinalNewlineFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                insert_final_newline = true
                """
        }
            .VerifyNoDiagnosticAsync(
                """
                // <auto-generated/>
                class C;
                """
            );

    [Test]
    public Task No_diagnostic_in_an_empty_file() =>
        new CSharpAnalyzerTest<FinalNewlineAnalyzer, DefaultVerifier>
        {
            ReferenceAssemblies = TestReferenceAssemblies.Net110,
            TestState =
                {
                    Sources = { string.Empty },
                    AnalyzerConfigFiles =
                        {
                            (
                                "/0/.editorconfig",
                                """
                                root = true
                                [*.cs]
                                insert_final_newline = true
                                """
                            )
                        }
                }
        }
            .RunAsync();
}
