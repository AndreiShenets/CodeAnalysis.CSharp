using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.UsingDirectives;
using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.LineEnd;

// Markers cover the removed whitespace. Fixtures are escaped so that their trailing whitespace stays visible.
public sealed class TrailingWhitespaceTests
{
#pragma warning disable ASCA0001
    [Test]
    public Task Fix_removes_whitespace_after_code_and_on_blank_lines() =>
        new UsingDirectiveVerifier<TrailingWhitespaceAnalyzer, TrailingWhitespaceFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                trim_trailing_whitespace = true
                """
        }
            .VerifyFixAsync(
                "class C↓  ↑\n" +
                "{↓\t↑\n" +
                "↓    ↑\n" +
                "    int _a;↓ \t ↑\n" +
                "}\n",
                "class C\n" +
                "{\n" +
                "\n" +
                "    int _a;\n" +
                "}\n"
            );
#pragma warning restore ASCA0001

#pragma warning disable ASCA0001
    [Test]
    public Task Fix_removes_whitespace_after_comments() =>
        new UsingDirectiveVerifier<TrailingWhitespaceAnalyzer, TrailingWhitespaceFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                trim_trailing_whitespace = true
                """
        }
            .VerifyFixAsync(
                "// Line.↓  ↑\n" +
                "/* First.↓  ↑\n" +
                "↓   ↑\n" +
                "   Last. */↓ ↑\n" +
                "class C;\n",
                "// Line.\n" +
                "/* First.\n" +
                "\n" +
                "   Last. */\n" +
                "class C;\n"
            );
#pragma warning restore ASCA0001

#pragma warning disable ASCA0001
    [Test]
    public Task Fix_removes_whitespace_in_documentation_comments() =>
        new UsingDirectiveVerifier<TrailingWhitespaceAnalyzer, TrailingWhitespaceFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                trim_trailing_whitespace = true
                """,
            DocumentationMode = DocumentationMode.Diagnose
        }
            .VerifyFixAsync(
                "/// <summary>↓ ↑\n" +
                "///↓ ↑\n" +
                "/// Text.↓  ↑\n" +
                "/// </summary>\n" +
                "class C;\n" +
                "\n" +
                "/**↓ ↑\n" +
                " * <summary>Text.</summary>↓ ↑\n" +
                " */\n" +
                "class D;\n",
                "/// <summary>\n" +
                "///\n" +
                "/// Text.\n" +
                "/// </summary>\n" +
                "class C;\n" +
                "\n" +
                "/**\n" +
                " * <summary>Text.</summary>\n" +
                " */\n" +
                "class D;\n"
            );
#pragma warning restore ASCA0001

#pragma warning disable ASCA0001
    [Test]
    public Task Fix_removes_whitespace_after_directives() =>
        new UsingDirectiveVerifier<TrailingWhitespaceAnalyzer, TrailingWhitespaceFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                trim_trailing_whitespace = true
                """
        }
            .VerifyFixAsync(
                "#region Types↓  ↑\n" +
                "#if true↓ ↑\n" +
                "class C;\n" +
                "#endif↓ ↑\n" +
                "#endregion↓\t↑\n",
                "#region Types\n" +
                "#if true\n" +
                "class C;\n" +
                "#endif\n" +
                "#endregion\n"
            );
#pragma warning restore ASCA0001

    [Test]
    public Task Fix_removes_whitespace_at_the_end_of_the_file() =>
        new UsingDirectiveVerifier<TrailingWhitespaceAnalyzer, TrailingWhitespaceFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                trim_trailing_whitespace = true
                """
        }
            .VerifyFixAsync(
                "class C;↓  ↑",
                "class C;"
            );

    [Test]
    public Task Fix_removes_a_no_break_space() =>
        new UsingDirectiveVerifier<TrailingWhitespaceAnalyzer, TrailingWhitespaceFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                trim_trailing_whitespace = true
                """
        }
            .VerifyFixAsync(
                "class C;↓\u00A0↑\n",
                "class C;\n"
            );

#pragma warning disable ASCA0001
    [Test]
    public Task Fix_keeps_crlf_line_endings() =>
        new UsingDirectiveVerifier<TrailingWhitespaceAnalyzer, TrailingWhitespaceFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                trim_trailing_whitespace = true
                """
        }
            .VerifyFixAsync(
                "class C↓ ↑\r\n" +
                "{↓ ↑\r\n" +
                "}\r\n",
                "class C\r\n" +
                "{\r\n" +
                "}\r\n"
            );
#pragma warning restore ASCA0001

#pragma warning disable ASCA0001
    [Test]
    public Task Fix_removes_whitespace_after_raw_string_openers() =>
        new UsingDirectiveVerifier<TrailingWhitespaceAnalyzer, TrailingWhitespaceFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                trim_trailing_whitespace = true
                """
        }
            .VerifyFixAsync(
                "class C\n" +
                "{\n" +
                "    string _a = \"\"\"↓  ↑\n" +
                "        text\n" +
                "        \"\"\";\n" +
                "    string _b = $\"\"\"↓  ↑\n" +
                "        {1}\n" +
                "        \"\"\";\n" +
                "    System.ReadOnlySpan<byte> P => \"\"\"↓  ↑\n" +
                "        text\n" +
                "        \"\"\"u8;\n" +
                "}\n",
                "class C\n" +
                "{\n" +
                "    string _a = \"\"\"\n" +
                "        text\n" +
                "        \"\"\";\n" +
                "    string _b = $\"\"\"\n" +
                "        {1}\n" +
                "        \"\"\";\n" +
                "    System.ReadOnlySpan<byte> P => \"\"\"\n" +
                "        text\n" +
                "        \"\"\"u8;\n" +
                "}\n"
            );
#pragma warning restore ASCA0001

#pragma warning disable ASCA0001
    [Test]
    public Task Fix_removes_whitespace_inside_an_interpolation() =>
        new UsingDirectiveVerifier<TrailingWhitespaceAnalyzer, TrailingWhitespaceFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                trim_trailing_whitespace = true
                """
        }
            .VerifyFixAsync(
                "class C\n" +
                "{\n" +
                "    string _a = $\"{↓ ↑\n" +
                "        1↓ ↑\n" +
                "    }\";\n" +
                "}\n",
                "class C\n" +
                "{\n" +
                "    string _a = $\"{\n" +
                "        1\n" +
                "    }\";\n" +
                "}\n"
            );
#pragma warning restore ASCA0001

#pragma warning disable ASCA0001
    [Test]
    public Task No_diagnostic_in_verbatim_strings() =>
        new UsingDirectiveVerifier<TrailingWhitespaceAnalyzer, TrailingWhitespaceFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                trim_trailing_whitespace = true
                """
        }
            .VerifyNoDiagnosticAsync(
                "class C\n" +
                "{\n" +
                "    string _a = @\"a  \n" +
                "  \n" +
                "b\";\n" +
                "    string _b = $@\"a  \n" +
                "{1}  \n" +
                "b\";\n" +
                "}\n"
            );
#pragma warning restore ASCA0001

#pragma warning disable ASCA0001
    [Test]
    public Task No_diagnostic_in_raw_strings() =>
        new UsingDirectiveVerifier<TrailingWhitespaceAnalyzer, TrailingWhitespaceFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                trim_trailing_whitespace = true
                """
        }
            .VerifyNoDiagnosticAsync(
                "class C\n" +
                "{\n" +
                "    string _a = \"\"\"\n" +
                "        a  \n" +
                "            \n" +
                "        b\n" +
                "        \"\"\";\n" +
                "    string _b = $\"\"\"\n" +
                "        a  \n" +
                "        {1}  \n" +
                "        b\n" +
                "        \"\"\";\n" +
                "    System.ReadOnlySpan<byte> P => \"\"\"\n" +
                "        a  \n" +
                "        \"\"\"u8;\n" +
                "}\n"
            );
#pragma warning restore ASCA0001

#pragma warning disable ASCA0001
    [Test]
    public Task No_diagnostic_in_disabled_code() =>
        new UsingDirectiveVerifier<TrailingWhitespaceAnalyzer, TrailingWhitespaceFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                trim_trailing_whitespace = true
                """
        }
            .VerifyNoDiagnosticAsync(
                "#if NEVER\n" +
                "class C;  \n" +
                "    \n" +
                "#endif\n" +
                "class D;\n"
            );
#pragma warning restore ASCA0001

#pragma warning disable ASCA0001
    [Test]
    public Task No_diagnostic_between_a_bare_cr_and_an_lf() =>
        new UsingDirectiveVerifier<TrailingWhitespaceAnalyzer, TrailingWhitespaceFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                trim_trailing_whitespace = true
                """
        }
            .VerifyNoDiagnosticAsync(
                "class C;\r  \n" +
                "class D;\n"
            );
#pragma warning restore ASCA0001

#pragma warning disable ASCA0001
    [Test]
    public Task No_diagnostic_in_a_file_with_a_syntax_error() =>
        new UsingDirectiveVerifier<TrailingWhitespaceAnalyzer, TrailingWhitespaceFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                trim_trailing_whitespace = true
                """,
            AllowCompilerErrors = true
        }
            .VerifyNoDiagnosticAsync(
                "class C  \n" +
                "{\n" +
                "    int _a = ;  \n" +
                "}\n"
            );
#pragma warning restore ASCA0001

    [Test]
    public Task No_diagnostic_when_trimming_is_off() =>
        new UsingDirectiveVerifier<TrailingWhitespaceAnalyzer, TrailingWhitespaceFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                trim_trailing_whitespace = false
                """
        }
            .VerifyNoDiagnosticAsync(
                "class C;  \n"
            );

    [Test]
    public Task No_diagnostic_when_trimming_is_off_for_the_file() =>
        new UsingDirectiveVerifier<TrailingWhitespaceAnalyzer, TrailingWhitespaceFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*]
                trim_trailing_whitespace = true
                [Test0.cs]
                trim_trailing_whitespace = false
                """
        }
            .VerifyNoDiagnosticAsync(
                "class C;  \n"
            );

    [Test]
    public Task No_diagnostic_without_the_setting() =>
        new UsingDirectiveVerifier<TrailingWhitespaceAnalyzer, TrailingWhitespaceFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                end_of_line = lf
                """
        }
            .VerifyNoDiagnosticAsync(
                "class C;  \n"
            );

    [Test]
    public Task No_diagnostic_with_an_invalid_setting() =>
        new UsingDirectiveVerifier<TrailingWhitespaceAnalyzer, TrailingWhitespaceFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                trim_trailing_whitespace = unset
                """
        }
            .VerifyNoDiagnosticAsync(
                "class C;  \n"
            );

#pragma warning disable ASCA0001
    [Test]
    public Task No_diagnostic_in_generated_code() =>
        new UsingDirectiveVerifier<TrailingWhitespaceAnalyzer, TrailingWhitespaceFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                trim_trailing_whitespace = true
                """
        }
            .VerifyNoDiagnosticAsync(
                "// <auto-generated/>\n" +
                "class C;  \n"
            );
#pragma warning restore ASCA0001
}
