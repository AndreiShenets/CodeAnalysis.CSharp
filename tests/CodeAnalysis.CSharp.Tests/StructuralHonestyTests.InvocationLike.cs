using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests;

// Legacy. Skipping all tests in this class
public partial class StructuralHonestyTests1
{
    [Test]
    public Task No_diagnostic_for_canonical_multiline_invocation() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public string M()
                {
                    return GetValue(
                        1,
                        2
                    );
                }

                private static string GetValue(int a, int b) => $"{a}:{b}";
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_multiline_invocation_in_top_level_statements() =>
        StructuralHonestyAnalyzer
            .CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                var value =
                    GetValue(
                        1,
                        2
                    );

                return;

                static string GetValue(int a, int b) => $"{a}:{b}";
                """
            );

    [Test]
    public Task Reports_diagnostic_and_fixes_multiline_invocation_in_top_level_statements() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                ↓return GetValue(
                    1,
                    2);

                static int GetValue(int a, int b) => $"{a}:{b}".Length;↑
                """,
                """
                return GetValue(
                    1,
                    2
                );

                static int GetValue(int a, int b) => $"{a}:{b}".Length;
                """
            );

    [Test]
    public Task Reports_diagnostic_and_fixes_multiline_invocation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                public string M()
                {
                    return GetValue(
                        1,
                        2);
                }

                private static string GetValue(int a, int b) => $"{a}:{b}";
            }↑
            """,
            """
            class C
            {
                public string M()
                {
                    return GetValue(
                        1,
                        2
                    );
                }

                private static string GetValue(int a, int b) => $"{a}:{b}";
            }
            """
        );

    [Test]
    public Task Preserves_named_argument_layout_in_multiline_invocation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                public string M()
                {
                    return GetValue(left: 1,
                        right: 2);
                }

                private static string GetValue(int left, int right) => $"{left}:{right}";
            }↑
            """,
            """
            class C
            {
                public string M()
                {
                    return GetValue(
                        left: 1,
                        right: 2
                    );
                }

                private static string GetValue(int left, int right) => $"{left}:{right}";
            }
            """
        );

    [Test]
    public Task Reports_diagnostic_and_fixes_multiline_await_invocation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓using System.Threading.Tasks;

            class C
            {
                public async Task<string> GetAsync()
                {
                    return await GetValueAsync(
                        1,
                        2);
                }

                private static Task<string> GetValueAsync(int a, int b) => Task.FromResult($"{a}:{b}");
            }↑
            """,
            """
            using System.Threading.Tasks;

            class C
            {
                public async Task<string> GetAsync()
                {
                    return await GetValueAsync(
                        1,
                        2
                    );
                }

                private static Task<string> GetValueAsync(int a, int b) => Task.FromResult($"{a}:{b}");
            }
            """
        );

    [Test]
    public Task Preserves_comment_trivia_in_multiline_invocation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                public string M()
                {
                    return GetValue(/* keep */ 1,
                        2);
                }

                private static string GetValue(int a, int b) => $"{a}:{b}";
            }↑
            """,
            """
            class C
            {
                public string M()
                {
                    return GetValue(/* keep */
                        1,
                        2
                    );
                }

                private static string GetValue(int a, int b) => $"{a}:{b}";
            }
            """
        );

    [Test]
    public Task Invocation_fix_is_idempotent() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public string M()
                {
                    return GetValue(
                        1,
                        2
                    );
                }

                private static string GetValue(int a, int b) => $"{a}:{b}";
            }
            """
        );

    [Test]
    public Task Leaves_directive_adjacent_invocation_unchanged() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public string M()
                {
                    return GetValue(1,
            #if DEBUG
                        2,
                        3,
            #else
                        4,
                        5,
            #endif
                        6);
                }

                private static string GetValue(int a, int b, int c, int d) => $"{a}:{b}:{c}:{d}";
            }
            """
        );
}
