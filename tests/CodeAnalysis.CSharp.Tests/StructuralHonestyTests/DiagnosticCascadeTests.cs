using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests;

public sealed class DiagnosticCascadeTests
{
    [Test]
    public Task Fix_constructor_arrow_move_and_required_expression_join_report_one_cascade() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓C()
                        : base() =>
                        System.GC.KeepAlive(this);↑
                }
                """,
                """
                class C
                {
                    C()
                        : base()
                        => System.GC.KeepAlive(this);
                }
                """
            );

    [Test]
    public Task Fix_constructor_required_join_does_not_absorb_original_expression_indentation_violation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓C()
                        : base() ↓=>
                System.GC.KeepAlive(this)↑;↑
                }
                """,
                """
                class C
                {
                    C()
                        : base()
                        => System.GC.KeepAlive(this);
                }
                """
            );

    [Test]
    public Task Fix_method_arrow_move_does_not_absorb_original_expression_indentation_violation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓int M<T>()
                        where T : class ↓=> // result
                0↑;↑
                }
                """,
                """
                class C
                {
                    int M<T>()
                        where T : class
                        => // result
                            0;
                }
                """
            );

    [Test]
    public Task Fix_method_arrow_move_does_not_absorb_original_expression_gap() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓int M<T>()
                        where T : class ↓=> // result

                        0↑;↑
                }
                """,
                """
                class C
                {
                    int M<T>()
                        where T : class
                        => // result
                            0;
                }
                """
            );

    [Test]
    public Task Fix_method_arrow_move_and_correctly_indented_expression_report_one_cascade() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓int M<T>()
                        where T : class => // result
                        0;↑
                }
                """,
                """
                class C
                {
                    int M<T>()
                        where T : class
                        => // result
                            0;
                }
                """
            );

    [Test]
    public Task Fix_constructor_arrow_move_does_not_absorb_original_expression_indentation_violation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓C()
                        : base() ↓=> // initialized
                System.GC.KeepAlive(this)↑;↑
                }
                """,
                """
                class C
                {
                    C()
                        : base()
                        => // initialized
                            System.GC.KeepAlive(this);
                }
                """
            );

    [Test]
    public Task Fix_constructor_arrow_move_and_correctly_indented_expression_report_one_cascade() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓C()
                        : base() => // initialized
                        System.GC.KeepAlive(this);↑
                }
                """,
                """
                class C
                {
                    C()
                        : base()
                        => // initialized
                            System.GC.KeepAlive(this);
                }
                """
            );

    [Test]
    public Task Fix_induced_list_reindent_does_not_absorb_original_indentation_violation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    string M() ↓ASCA0001↓=> Get↓(
                1
                    )↑↑;

                    static string Get(int value) => string.Empty;
                }
                """,
                """
                class C
                {
                    string M() =>
                        Get(
                            1
                        );

                    static string Get(int value) => string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_induced_list_reindent_does_not_absorb_independent_entry_separation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    string M() ↓ASCA0001↓=> Get↓(
                        1, 2
                    )↑↑;

                    static string Get(int first, int second) => string.Empty;
                }
                """,
                """
                class C
                {
                    string M() =>
                        Get(
                            1,
                            2
                        );

                    static string Get(int first, int second) => string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_leading_arrow_join_that_introduces_argument_width_pressure_reports_one_cascade() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .WithMaxLineLength(15)
            .VerifyAsync(
                """
                class C
                {
                  int M(int x)
                    ↓=>
                      M(12345)↑;
                }
                """,
                """
                class C
                {
                  int M(int x)
                    => M(
                      12345
                    );
                }
                """
            );

    [Test]
    public Task Fix_indentation_repair_that_introduces_width_pressure_reports_one_cascade() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class C
                {
                ↓int M() => 0;↑
                }
                """,
                """
                class C
                {
                    int M() =>
                        0;
                }
                """
            );

    [Test]
    public Task Fix_indentation_repair_and_already_required_width_correction_stay_independent() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class C
                {
                ↓ASCA0001↓int M() ↓=>       0↑;↑
                }
                """,
                """
                class C
                {
                    int M() =>
                        0;
                }
                """
            );

    [Test]
    public Task Fix_continued_section_and_clause_width_share_one_diagnostic() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓record C<T, U> where T : class where U : class, System.IDisposable, new();↑
                """,
                """
                record C<T, U>
                    where T : class
                    where U
                        : class,
                        System.IDisposable,
                        new();
                """
            );

    [Test]
    public Task Fix_independent_sibling_blocks_do_not_report_unchanged_argument_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    System.Func<int> value = F(
                        () => ↓{ return 1; }↑,
                        () => ↓{ return 2; }↑
                    );
                    static System.Func<int> F(System.Func<int> first, System.Func<int> second) => first;
                }
                """,
                """
                class C
                {
                    System.Func<int> value = F(
                        () => {
                            return 1;
                        },
                        () => {
                            return 2;
                        }
                    );
                    static System.Func<int> F(System.Func<int> first, System.Func<int> second) => first;
                }
                """
            );

    [Test]
    public Task Fix_newly_multiline_block_and_list_report_only_changed_arrow_owner() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    int M() ↓=> F(() => { return 1; })↑;
                    static int F(System.Func<int> value) => value();
                }
                """,
                """
                class C
                {
                    int M() =>
                        F(
                            () => {
                                return 1;
                            }
                        );
                    static int F(System.Func<int> value) => value();
                }
                """
            );

    [Test]
    public Task Fix_malformed_method_list_does_not_report_unchanged_struct_or_method() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                struct S
                {
                    void M↓(
                    int first, int second
                    )↑
                    { }
                }
                """,
                """
                struct S
                {
                    void M(
                        int first,
                        int second
                    )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_overlong_struct_header_and_independent_nested_block_report_both_owners() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓ASCA0001↓struct S<T, U> where T : class where U : class
                {
                    void M()
                    ↓{ return; }↑
                }↑
                """,
                """
                struct S<T, U>
                    where T : class
                    where U : class
                {
                    void M()
                    {
                        return;
                    }
                }
                """
            );

    [Test]
    public Task Fix_authored_multiline_list_and_independent_block_report_both_owners() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    System.Func<int> value = F↓ASCA0001↓(
                        () => ↓{ return 1; }↑, () => 2
                    )↑;
                    static System.Func<int> F(System.Func<int> first, System.Func<int> second) => first;
                }
                """,
                """
                class C
                {
                    System.Func<int> value = F(
                        () => {
                            return 1;
                        },
                        () => 2
                    );
                    static System.Func<int> F(System.Func<int> first, System.Func<int> second) => first;
                }
                """
            );

    [Test]
    public Task Fix_sibling_declarations_retain_separate_diagnostics_under_unchanged_struct() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                struct S
                {
                    ↓public
                    S() { }↑

                    ↓public
                    S(int value) { }↑
                }
                """,
                """
                struct S
                {
                    public
                        S()
                    { }

                    public
                        S(int value)
                    { }
                }
                """
            );

    [Test]
    public Task Fix_arrow_placement_and_induced_list_reindent_report_only_arrow_owner() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    string M() ↓=> Get(
                        1
                    )↑;

                    static string Get(int value) => string.Empty;
                }
                """,
                """
                class C
                {
                    string M() =>
                        Get(
                            1
                        );

                    static string Get(int value) => string.Empty;
                }
                """
            );
}
