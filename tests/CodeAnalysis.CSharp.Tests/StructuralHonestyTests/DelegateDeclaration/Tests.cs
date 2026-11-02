using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.DelegateDeclaration;

[Skip(
    "Legacy coverage pending reconciliation with reviewed Syntax/DelegateDeclaration tests under "
    + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/35; update superseded expectations before re-enabling."
)]
public class Tests
{
    [Test]
    public Task No_diagnostic_for_unconstrained_delegate() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate void D(int value);
            """
        );

    [Test]
    public Task No_diagnostic_for_one_inline_clause_with_multiple_constraints() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate void D<T>() where T : class, System.IDisposable, new();
            """
        );

    [Test]
    public Task No_diagnostic_for_two_inline_variant_clauses() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate U D<in T, out U>(T value) where T : class where U : class;
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_multiline_section() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate void D<T, U>()
                where T
                    : class,
                    new()
                where U : struct;
            """
        );

    [Test]
    public Task Diagnostic_for_parent_only_single_clause_violation() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓delegate void D<T>()
            where T : class;↑
            """
        );

    [Test]
    public Task Diagnostic_for_lists_and_both_clause_interiors() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓delegate void D<T,
            U>(T first,
            U second) where T : class,
            new() where U : class,
            new();↑
            """
        );

    [Test]
    public Task Fix_three_fitting_clauses_expand_by_count() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T, U, V>() where T : class where U : class where V : class;↑
                """,
                """
                delegate void D<T, U, V>()
                    where T : class
                    where U : class
                    where V : class;
                """
            );

    [Test]
    public Task Fix_authored_sibling_break_expands_whole_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T, U>() where T : class
                    where U : class;↑
                """,
                """
                delegate void D<T, U>()
                    where T : class
                    where U : class;
                """
            );

    [Test]
    public Task Fix_sibling_attached_to_canonical_constraint_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T, U>()
                    where T
                        : class,
                        new() where U : class,
                new();↑
                """,
                """
                delegate void D<T, U>()
                    where T
                        : class,
                        new()
                    where U
                        : class,
                        new();
                """
            );

    [Test]
    public Task No_diagnostic_for_width_one_below_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                delegate void D<T>() where T : class;
                """
            );

    [Test]
    public Task No_diagnostic_for_width_equal_to_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(37)
            .VerifyAsync(
                """
                delegate void D<T>() where T : class;
                """
            );

    [Test]
    public Task Fix_width_one_above_limit_moves_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                ↓delegate void D<T>() where T : class;↑
                """,
                """
                delegate void D<T>()
                    where T : class;
                """
            );

    [Test]
    public Task Fix_terminator_suffix_expands_clause_at_one_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(46)
            .VerifyAsync(
                """
                ↓delegate void D<T>() where T : class, System.IDisposable, new();↑
                """,
                """
                delegate void D<T>()
                    where T
                        : class,
                        System.IDisposable,
                        new();
                """
            );

    [Test]
    public Task Fix_section_placement_stops_at_clause_width_equality() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(47)
            .VerifyAsync(
                """
                ↓delegate void D<T>() where T : class, System.IDisposable, new();↑
                """,
                """
                delegate void D<T>()
                    where T : class, System.IDisposable, new();
                """
            );

    [Test]
    public Task Fix_continues_left_when_both_clauses_remain_overlong() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓delegate void D<T, U>() where T : class, System.IDisposable, new() where U : class, System.IDisposable, new();↑
                """,
                """
                delegate void D<T, U>()
                    where T
                        : class,
                        System.IDisposable,
                        new()
                    where U
                        : class,
                        System.IDisposable,
                        new();
                """
            );

    [Test]
    public Task No_diagnostic_for_exhausted_width_on_opaque_constraint_line() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                delegate void D<T>()
                    where T
                        : System.IDisposable;
                """
            );

    [Test]
    public Task Fix_empty_parameter_list_is_skipped_before_generic_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓delegate void D<TFirstName, TSecondName>() where TFirstName : class;↑
                """,
                """
                delegate void D<
                    TFirstName,
                    TSecondName
                >()
                    where TFirstName : class;
                """
            );

    [Test]
    public Task Fix_type_parameter_splitting_is_last_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓delegate void D<TFirstName, TSecondName>(TFirstName first, TSecondName second) where TFirstName : class;↑
                """,
                """
                delegate void D<
                    TFirstName,
                    TSecondName
                >(
                    TFirstName first,
                    TSecondName second
                )
                    where TFirstName : class;
                """
            );

    [Test]
    public Task Fix_parameter_chopping_stops_before_type_parameter_splitting() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓delegate void D<T, U>(T first, U second) where T : class where U : class;↑
                """,
                """
                delegate void D<T, U>(
                    T first,
                    U second
                )
                    where T : class
                    where U : class;
                """
            );

    [Test]
    public Task Fix_rightmost_overlong_clause_keeps_fitting_left_clause_inline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓delegate void D<T, U>(T first, U second) where T : class where U : class, System.IDisposable, new();↑
                """,
                """
                delegate void D<T, U>(T first, U second)
                    where T : class
                    where U
                        : class,
                        System.IDisposable,
                        new();
                """
            );

    [Test]
    public Task Fix_section_width_precedes_clause_and_list_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓delegate void D<T, U>(T first, U second) where T : class where U : class;↑
                """,
                """
                delegate void D<T, U>(T first, U second)
                    where T : class
                    where U : class;
                """
            );

    [Test]
    public Task Fix_single_clause_start_is_discovered_by_delegate() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T>()
                where T : class;↑
                """,
                """
                delegate void D<T>()
                    where T : class;
                """
            );
}
