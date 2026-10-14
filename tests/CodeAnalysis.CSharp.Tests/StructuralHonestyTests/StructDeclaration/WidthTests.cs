using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.StructDeclaration;

public class WidthTests
{
    [Test]
    public Task Fix_sibling_suffix_is_remeasured_after_section_replacement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(39)
            .VerifyAsync(
                """
                ↓ASCA0001↓struct S<T> ↓where T : class↑ { }↑ struct Other { }
                """,
                """
                struct S<T>
                    where T
                        : class { } struct Other { }
                """
            );

    [Test]
    public Task Fix_container_prefix_remeasured_after_primary_parameter_replacement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                class LongContainer { struct S↓<T>↑↓(int value)↑ { public int Value = value; } }
                """,
                """
                class LongContainer { struct S<
                    T
                >(
                    int value
                ) { public int Value = value; } }
                """
            );

    [Test]
    public Task Fix_same_line_container_prefix_contributes_to_section_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class Container { ↓struct S<T> where T : class { }↑ }
                """,
                """
                class Container { struct S<T>
                    where T : class { } }
                """
            );

    [Test]
    public Task Fix_same_line_sibling_suffix_contributes_to_section_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓struct S<T> where T : class { }↑ struct Other { }
                """,
                """
                struct S<T>
                    where T : class { } struct Other { }
                """
            );

    [Test]
    public Task No_diagnostic_for_inline_section_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(31)
            .VerifyAsync(
                """
                struct S<T> where T : class { }
                """
            );

    [Test]
    public Task No_diagnostic_for_inline_section_below_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                struct S<T> where T : class { }
                """
            );

    [Test]
    public Task Fix_inline_section_one_over_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓struct S<T> where T : class { }↑
                """,
                """
                struct S<T>
                    where T : class { }
                """
            );

    [Test]
    public Task Fix_whole_section_even_when_last_clause_movement_would_suffice() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓struct S<T, U> where T : class where U : struct { }↑
                """,
                """
                struct S<T, U>
                    where T : class
                    where U : struct { }
                """
            );

    [Test]
    public Task Fix_rightmost_clause_only_when_earlier_clause_fits() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                ↓ASCA0001↓struct S<T, U> where T : class ↓where U : class, System.IDisposable, new()↑ { }↑
                """,
                """
                struct S<T, U>
                    where T : class
                    where U
                        : class,
                        System.IDisposable,
                        new() { }
                """
            );

    [Test]
    public Task Fix_continues_left_when_both_clause_lines_remain_overlong() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓ASCA0001↓struct S<T, U> ↓where T : class, System.IDisposable, new()↑ ↓where U : class, System.IDisposable, new()↑ { }↑
                """,
                """
                struct S<T, U>
                    where T
                        : class,
                        System.IDisposable,
                        new()
                    where U
                        : class,
                        System.IDisposable,
                        new() { }
                """
            );

    [Test]
    public Task Fix_section_one_over_limit_requires_clause_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(49)
            .VerifyAsync(
                """
                ↓ASCA0001↓struct S<T> ↓where T : class, System.IDisposable, new()↑ { }↑
                """,
                """
                struct S<T>
                    where T
                        : class,
                        System.IDisposable,
                        new() { }
                """
            );

    [Test]
    public Task Fix_parameters_before_type_parameter_fallback_and_stops() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓ASCA0001↓struct S<T, U>↓(int first, int second)↑ where T : class where U : class
                {
                    public int Value = first + second;
                }↑
                """,
                """
                struct S<T, U>(
                    int first,
                    int second
                )
                    where T : class
                    where U : class
                {
                    public int Value = first + second;
                }
                """
            );

    [Test]
    public Task Fix_type_parameters_after_parameters_when_still_needed() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓ASCA0001↓struct S↓<TFirstLongName, TSecondLongName>↑↓(int value)↑ ↓where TFirstLongName : class↑
                {
                    public int Value = value;
                }↑
                """,
                """
                struct S<
                    TFirstLongName,
                    TSecondLongName
                >(
                    int value
                )
                    where TFirstLongName
                        : class
                {
                    public int Value = value;
                }
                """
            );

    [Test]
    public Task Fix_empty_primary_constructor_skips_to_type_parameter_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓ASCA0001↓struct S↓<TFirstLongName, TSecondLongName>↑() ↓where TFirstLongName : class↑ { }↑
                """,
                """
                struct S<
                    TFirstLongName,
                    TSecondLongName
                >()
                    where TFirstLongName
                        : class { }
                """
            );

    [Test]
    public Task No_diagnostic_for_exhausted_constraint_and_header_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                struct AnUnavoidablyLongStructName<
                    T
                >
                    where T
                        : System.IDisposable
                { }
                """
            );

    [Test]
    public Task Fix_long_final_exterior_comment_preserved_without_body_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓ASCA0001↓struct S<T> ↓where T : class↑ { }↑ // This final exterior comment remains unavoidably long.
                """,
                """
                struct S<T>
                    where T
                        : class { } // This final exterior comment remains unavoidably long.
                """
            );

    [Test]
    public Task Fix_section_placement_satisfies_exact_width_before_clause_or_type_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓struct S<T> where T : class, System.IDisposable, new() { }↑
                """,
                """
                struct S<T>
                    where T : class, System.IDisposable, new() { }
                """
            );
}
