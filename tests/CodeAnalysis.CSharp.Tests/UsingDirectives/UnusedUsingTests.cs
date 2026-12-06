using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.UsingDirectives;

public sealed class UnusedUsingTests
{
    [Test]
    public Task Fix_removes_unused_usings_and_keeps_those_needed_by_types_extensions_and_crefs() =>
        new UsingDirectiveVerifier<UnusedUsingAnalyzer, UnusedUsingFixProvider>()
            .VerifyFixAsync(
                """
                using System;
                using System.Linq;
                ↓using System.Text;↑
                using System.Text.Json;
                ↓using static System.Math;↑
                ↓using Text = System.String;↑

                /// <summary>Wraps <see cref="JsonSerializer"/>.</summary>
                class C
                {
                    Type Type => typeof(C);
                    int First(int[] values) => values.First();
                }
                """,
                """
                using System;
                using System.Linq;
                using System.Text.Json;

                /// <summary>Wraps <see cref="JsonSerializer"/>.</summary>
                class C
                {
                    Type Type => typeof(C);
                    int First(int[] values) => values.First();
                }
                """
            );

    [Test]
    public Task Fix_gives_the_same_result_when_documentation_comments_are_parsed() =>
        new UsingDirectiveVerifier<UnusedUsingAnalyzer, UnusedUsingFixProvider>
        {
            DocumentationMode = DocumentationMode.Parse
        }
            .VerifyFixAsync(
                """
                ↓using System.Text;↑
                using System.Text.Json;

                /// <summary>Wraps <see cref="JsonSerializer"/>.</summary>
                class C;
                """,
                """
                using System.Text.Json;

                /// <summary>Wraps <see cref="JsonSerializer"/>.</summary>
                class C;
                """
            );

    [Test]
    public Task Fix_removes_the_whole_list_with_its_blank_line() =>
        new UsingDirectiveVerifier<UnusedUsingAnalyzer, UnusedUsingFixProvider>()
            .VerifyFixAsync(
                """
                ↓using System;↑
                ↓using System.Linq;↑

                class C;
                """,
                """
                class C;
                """
            );

    [Test]
    public Task Fix_removes_usings_inside_a_namespace() =>
        new UsingDirectiveVerifier<UnusedUsingAnalyzer, UnusedUsingFixProvider>()
            .VerifyFixAsync(
                """
                namespace N;

                ↓using System;↑

                class C;
                """,
                """
                namespace N;

                class C;
                """
            );

    [Test]
    public Task Fix_removes_attached_comments_and_keeps_the_file_header_and_detached_comments() =>
        new UsingDirectiveVerifier<UnusedUsingAnalyzer, UnusedUsingFixProvider>()
            .VerifyFixAsync(
                """
                // Copyright

                // For Enumerable
                ↓using System.Linq;↑
                using System; // For Type
                // Detached

                // For StringBuilder
                ↓using System.Text;↑ // Trailing

                class C
                {
                    Type Type => typeof(C);
                }
                """,
                """
                // Copyright

                using System; // For Type
                // Detached

                class C
                {
                    Type Type => typeof(C);
                }
                """
            );

    [Test]
    public Task Fix_keeps_the_top_comment_without_a_blank_line_after_it() =>
        new UsingDirectiveVerifier<UnusedUsingAnalyzer, UnusedUsingFixProvider>()
            .VerifyFixAsync(
                """
                // Copyright
                ↓using System.Text;↑
                using System;

                class C
                {
                    Type Type => typeof(C);
                }
                """,
                """
                // Copyright
                using System;

                class C
                {
                    Type Type => typeof(C);
                }
                """
            );

    [Test]
    public Task Fix_keeps_the_top_comment_when_global_usings_replace_the_whole_list() =>
        new UsingDirectiveVerifier<UnusedUsingAnalyzer, UnusedUsingFixProvider>
        {
            OtherFiles =
                [
                    """
                    global using System;
                    """
                ]
        }
            .VerifyFixAsync(
                """
                // Copyright
                ↓using System;↑

                class C
                {
                    Type Type => typeof(C);
                }
                """,
                """
                // Copyright

                class C
                {
                    Type Type => typeof(C);
                }
                """
            );

    [Test]
    public Task Fix_keeps_preprocessor_directives_and_suppressed_usings() =>
        new UsingDirectiveVerifier<UnusedUsingAnalyzer, UnusedUsingFixProvider>
        {
            SkipSuppressionCheck = true
        }
            .VerifyFixAsync(
                """
                #nullable enable
                ↓using System;↑
                #pragma warning disable ASCA0002
                using System.Linq;
                #pragma warning restore ASCA0002
                ↓using System.Text;↑

                class C;
                """,
                """
                #nullable enable
                #pragma warning disable ASCA0002
                using System.Linq;
                #pragma warning restore ASCA0002

                class C;
                """
            );

    [Test]
    public Task Fix_removes_usings_when_every_conditional_branch_is_active() =>
        new UsingDirectiveVerifier<UnusedUsingAnalyzer, UnusedUsingFixProvider>()
            .VerifyFixAsync(
                """
                ↓using System;↑
                using System.Linq;

                class C
                {
                #if !MISSING
                    int First(int[] values) => values.First();
                #endif
                }
                """,
                """
                using System.Linq;

                class C
                {
                #if !MISSING
                    int First(int[] values) => values.First();
                #endif
                }
                """
            );

    [Test]
    public Task No_diagnostic_in_a_file_with_disabled_code() =>
        new UsingDirectiveVerifier<UnusedUsingAnalyzer, UnusedUsingFixProvider>()
            .VerifyNoDiagnosticAsync(
                """
                using System.Text.Json;

                class C
                {
                #if MISSING
                    string M() => JsonSerializer.Serialize(1);
                #endif
                }
                """
            );

    [Test]
    public Task No_diagnostic_in_a_file_with_compile_errors() =>
        new UsingDirectiveVerifier<UnusedUsingAnalyzer, UnusedUsingFixProvider>
        {
            AllowCompilerErrors = true
        }
            .VerifyNoDiagnosticAsync(
                """
                using System.Text;

                class C
                {
                    Unknown Value;
                }
                """
            );

    [Test]
    public Task Fix_removes_usings_when_a_compiler_warning_is_treated_as_an_error() =>
        new UsingDirectiveVerifier<UnusedUsingAnalyzer, UnusedUsingFixProvider>
        {
            AllowCompilerErrors = true,
            TreatWarningsAsErrors = true
        }
            .VerifyFixAsync(
                """
                ↓using System;↑

                class C
                {
                    int _unused;
                }
                """,
                """
                class C
                {
                    int _unused;
                }
                """
            );

    [Test]
    public Task No_diagnostic_in_generated_code() =>
        new UsingDirectiveVerifier<UnusedUsingAnalyzer, UnusedUsingFixProvider>()
            .VerifyNoDiagnosticAsync(
                """
                // <auto-generated/>
                using System;

                class C;
                """
            );

    // Threading is needed only by a field type, in a file that is not the first one analyzed.
    // Roslyn's per-file diagnostics can miss such usage.
    [Test]
    public Task Fix_removes_global_usings_that_no_project_file_needs() =>
        new UsingDirectiveVerifier<UnusedUsingAnalyzer, UnusedUsingFixProvider>
        {
            OtherFiles =
                [
                    """
                    class First;
                    """,
                    """
                    class Second
                    {
                        Thread Thread;
                    }
                    """
                ]
        }
            .VerifyFixAsync(
                """
                ↓global using System.Net;↑
                global using System.Threading;
                """,
                """
                global using System.Threading;
                """
            );

    [Test]
    public Task No_diagnostic_for_global_usings_when_another_file_has_disabled_code() =>
        new UsingDirectiveVerifier<UnusedUsingAnalyzer, UnusedUsingFixProvider>
        {
            OtherFiles =
                [
                    """
                    class C
                    {
                    #if MISSING
                        string M() => JsonSerializer.Serialize(1);
                    #endif
                    }
                    """
                ]
        }
            .VerifyNoDiagnosticAsync(
                """
                global using System.Text.Json;
                """
            );

    [Test]
    public Task No_diagnostic_for_global_usings_when_another_file_has_compile_errors() =>
        new UsingDirectiveVerifier<UnusedUsingAnalyzer, UnusedUsingFixProvider>
        {
            AllowCompilerErrors = true,
            OtherFiles =
                [
                    """
                    class C
                    {
                        Unknown Value;
                    }
                    """
                ]
        }
            .VerifyNoDiagnosticAsync(
                """
                global using System.Text;
                """
            );
}
