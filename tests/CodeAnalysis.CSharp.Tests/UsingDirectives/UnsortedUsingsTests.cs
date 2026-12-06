using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.UsingDirectives;

// The diagnostic marks the first using of a list that is out of order or follows a blank line.
public sealed class UnsortedUsingsTests
{
    [Test]
    public Task Fix_orders_namespaces_then_static_then_aliases_with_system_first() =>
        new UsingDirectiveVerifier<UnsortedUsingsAnalyzer, UnsortedUsingsFixProvider>()
            .VerifyFixAsync(
                """
                using Text = System.String;
                ↓using Alpha.Tools;↑
                using Number = System.Int32;
                using static Alpha.Tools.Helper;
                using static System.Math;
                using System.Linq;
                using Alpha;
                using System;

                namespace Alpha
                {
                    class A;
                }

                namespace Alpha.Tools
                {
                    static class Helper;
                }
                """,
                """
                using System;
                using System.Linq;
                using Alpha;
                using Alpha.Tools;
                using static System.Math;
                using static Alpha.Tools.Helper;
                using Number = System.Int32;
                using Text = System.String;

                namespace Alpha
                {
                    class A;
                }

                namespace Alpha.Tools
                {
                    static class Helper;
                }
                """
            );

    [Test]
    public Task Fix_orders_global_usings_in_a_file_without_a_final_newline() =>
        new UsingDirectiveVerifier<UnsortedUsingsAnalyzer, UnsortedUsingsFixProvider>()
            .VerifyFixAsync(
                """
                global using Text = System.String;
                ↓global using static System.Math;↑
                global using System.Linq;
                global using System;
                using System.Text;
                using System.IO;
                """,
                """
                global using System;
                global using System.Linq;
                global using static System.Math;
                global using Text = System.String;
                using System.IO;
                using System.Text;
                """
            );

    [Test]
    public Task No_diagnostic_when_names_are_ordered_by_part_ignoring_case() =>
        new UsingDirectiveVerifier<UnsortedUsingsAnalyzer, UnsortedUsingsFixProvider>()
            .VerifyNoDiagnosticAsync(
                """
                using System;
                using Data;
                using Data.Zeta;
                using Data_Old;
                using data2;
                using DataAccess;
                using Systematic;

                namespace Data { class A; }
                namespace Data.Zeta { class A; }
                namespace Data_Old { class A; }
                namespace data2 { class A; }
                namespace DataAccess { class A; }
                namespace Systematic { class A; }
                """
            );

    [Test]
    public Task Fix_ignores_the_editorconfig_sorting_options() =>
        new UsingDirectiveVerifier<UnsortedUsingsAnalyzer, UnsortedUsingsFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                dotnet_sort_system_directives_first = false
                dotnet_separate_import_directive_groups = true
                """
        }
            .VerifyFixAsync(
                """
                using Alpha;

                ↓using System;↑

                namespace Alpha
                {
                    class A;
                }
                """,
                """
                using System;
                using Alpha;

                namespace Alpha
                {
                    class A;
                }
                """
            );

    [Test]
    public Task Fix_removes_blank_lines_from_a_sorted_list() =>
        new UsingDirectiveVerifier<UnsortedUsingsAnalyzer, UnsortedUsingsFixProvider>()
            .VerifyFixAsync(
                """
                using System;
                using System.IO;

                ↓using System.Linq;↑


                // For StringBuilder

                using System.Text;

                class C;
                """,
                """
                using System;
                using System.IO;
                using System.Linq;
                // For StringBuilder
                using System.Text;

                class C;
                """
            );

    [Test]
    public Task Fix_moves_attached_comments_and_keeps_the_file_header_on_top() =>
        new UsingDirectiveVerifier<UnsortedUsingsAnalyzer, UnsortedUsingsFixProvider>()
            .VerifyFixAsync(
                """
                // Copyright

                // For Enumerable
                using System.Linq;
                ↓using System;↑ // For Type

                class C;
                """,
                """
                // Copyright

                using System; // For Type
                // For Enumerable
                using System.Linq;

                class C;
                """
            );

    [Test]
    public Task Fix_keeps_the_top_comment_without_a_blank_line_after_it() =>
        new UsingDirectiveVerifier<UnsortedUsingsAnalyzer, UnsortedUsingsFixProvider>()
            .VerifyFixAsync(
                """
                // Copyright
                using System.Linq;
                ↓using System;↑

                class C;
                """,
                """
                // Copyright
                using System;
                using System.Linq;

                class C;
                """
            );

    [Test]
    public Task Fix_keeps_preprocessor_directives_before_the_list_on_top() =>
        new UsingDirectiveVerifier<UnsortedUsingsAnalyzer, UnsortedUsingsFixProvider>()
            .VerifyFixAsync(
                """
                #nullable enable
                using System.Linq;
                ↓using System;↑

                class C;
                """,
                """
                #nullable enable
                using System;
                using System.Linq;

                class C;
                """
            );

    [Test]
    public Task No_diagnostic_when_a_preprocessor_directive_is_inside_the_list() =>
        new UsingDirectiveVerifier<UnsortedUsingsAnalyzer, UnsortedUsingsFixProvider>()
            .VerifyNoDiagnosticAsync(
                """
                using System.Text;
                #if !MISSING
                using System.Linq;
                #endif

                using System;

                class C;
                """
            );

    [Test]
    public Task Fix_orders_each_namespace_list_separately() =>
        new UsingDirectiveVerifier<UnsortedUsingsAnalyzer, UnsortedUsingsFixProvider>()
            .VerifyFixAsync(
                """
                using System.Text;

                namespace First
                {
                    using System.Linq;
                    ↓using System;↑

                    class C;
                }

                namespace Second
                {
                    using System.Linq;
                    ↓using System.IO;↑

                    class C;
                }
                """,
                """
                using System.Text;

                namespace First
                {
                    using System;
                    using System.Linq;

                    class C;
                }

                namespace Second
                {
                    using System.IO;
                    using System.Linq;

                    class C;
                }
                """
            );

    [Test]
    public Task Fix_puts_reordered_usings_from_one_line_on_their_own_lines() =>
        new UsingDirectiveVerifier<UnsortedUsingsAnalyzer, UnsortedUsingsFixProvider>()
            .VerifyFixAsync(
                """
                using System.Linq; ↓using System;↑ // For Type

                class C;
                """,
                """
                using System; // For Type
                using System.Linq;

                class C;
                """
            );

#pragma warning disable ASCA0001
    [Test]
    public Task Fix_separates_usings_with_the_configured_line_ending() =>
        new UsingDirectiveVerifier<UnsortedUsingsAnalyzer, UnsortedUsingsFixProvider>
        {
            EditorConfig =
                """
                root = true
                [*.cs]
                end_of_line = crlf
                """
        }
            .VerifyFixAsync(
                "using System.Linq; ↓using System;↑",
                "using System;\r\n" +
                "using System.Linq;"
            );
#pragma warning restore ASCA0001

    [Test]
    public Task No_diagnostic_in_generated_code() =>
        new UsingDirectiveVerifier<UnsortedUsingsAnalyzer, UnsortedUsingsFixProvider>()
            .VerifyNoDiagnosticAsync(
                """
                // <auto-generated/>
                using System.Linq;
                using System;

                class C;
                """
            );
}
