using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ClassDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class WidthTests
{
    [Test]
    public Task Fix_class_clause_width_keeps_nested_delegate_within_its_own_bounds() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                ↓class Outer<T>
                where T : class { delegate void D<U>() where U : class; } class Following { }↑
                """,
                """
                class Outer<T>
                    where T
                        : class { delegate void D<U>() where U : class; }
                class Following { }
                """
            );

    [Test]
    public Task Fix_root_separation_keeps_fitting_argument_list_compact_after_class_rewrite() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                ↓class Outer<T>
                where T : class { string value = nameof(Outer<T>); } class Following { }↑
                """,
                """
                class Outer<T>
                    where T : class { string value = nameof(Outer<T>); }
                class Following { }
                """
            );

    [Test]
    public Task Fix_argument_list_measures_current_class_context_after_class_rewrite() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(55)
            .VerifyAsync(
                """
                ↓class Outer<T>
                where T : class { string value = nameof(Outer<T>); } class Following { }↑
                """,
                """
                class Outer<T>
                    where T : class { string value = nameof(
                    Outer<T>
                ); }
                class Following { }
                """
            );

    [Test]
    public Task Fix_nested_struct_clause_excludes_following_declaration_after_class_rewrite() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class Outer<T>
                where T : class {
                    struct S<U>
                        where U : class { } } class FollowingLongName { }↑
                """,
                """
                class Outer<T>
                    where T : class {
                    struct S<U>
                        where U : class { } }
                class FollowingLongName { }
                """
            );

    [Test]
    public Task Fix_delegate_type_parameter_list_excludes_exterior_width_after_class_rewrite() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                ↓class Outer<T>
                where T : class { delegate void D<U>(); } class Following { }↑
                """,
                """
                class Outer<T>
                    where T : class { delegate void D<U>(); }
                class Following { }
                """
            );

    [Test]
    public Task Fix_delegate_parameter_list_excludes_exterior_width_after_class_rewrite() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                ↓class Outer<T>
                where T : class { delegate void D(int value); } class Following { }↑
                """,
                """
                class Outer<T>
                    where T : class { delegate void D(int value); }
                class Following { }
                """
            );

    [Test]
    public Task Fix_nested_width_excludes_two_rewritten_enclosing_classes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                ↓class Outer<T>
                where T : class { class Middle<U>
                where U : class { class Nested<V> where V : class { } } } class Following { }↑
                """,
                """
                class Outer<T>
                    where T : class { class Middle<U>
                    where U : class { class Nested<V> where V : class { } } }
                class Following { }
                """
            );

    [Test]
    public Task Fix_nested_width_stops_at_physical_break_before_exterior_suffix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                ↓class Outer<T>
                where T : class { class Nested<U> where U : class { } }
                class Following { }↑
                """,
                """
                class Outer<T>
                    where T : class { class Nested<U> where U : class { } }
                class Following { }
                """
            );

    [Test]
    public Task Fix_root_separation_preserves_fitting_nested_class_with_exterior_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓class Outer { class Nested<T> where T : class { } } class Following { }↑
                """,
                """
                class Outer { class Nested<T> where T : class { } }
                class Following { }
                """
            );

    [Test]
    public Task Fix_nested_section_excludes_exterior_width_after_enclosing_class_rewrite() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                ↓class Outer<T>
                where T : class { class Nested<U> where U : class { } } class Following { }↑
                """,
                """
                class Outer<T>
                    where T : class { class Nested<U> where U : class { } }
                class Following { }
                """
            );

    [Test]
    public Task Fix_section_correction_excludes_namespace_prefix_from_list_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓namespace ExceptionallyLongNamespace { class C<T>
                where T : class { } }↑
                """,
                """
                namespace ExceptionallyLongNamespace { class C<T>
                    where T : class { } }
                """
            );

    [Test]
    public Task Fix_section_indentation_excludes_following_declaration_from_clause_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓class C<T>
                where T : class { } class Following { }↑
                """,
                """
                class C<T>
                    where T : class { }
                class Following { }
                """
            );

    [Test]
    public Task No_diagnostic_one_column_below_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(31)
            .VerifyAsync(
                """
                class C<T> where T : class { }
                """
            );

    [Test]
    public Task No_diagnostic_at_exact_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C<T> where T : class { }
                """
            );

    [Test]
    public Task Fix_section_one_column_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                ↓class C<T> where T : class { }↑
                """,
                """
                class C<T>
                    where T : class { }
                """
            );

    [Test]
    public Task Fix_section_stops_at_exact_clause_line_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C<T> where T : class, System.IDisposable, new() { }↑
                """,
                """
                class C<T>
                    where T : class, System.IDisposable, new() { }
                """
            );

    [Test]
    public Task Fix_rightmost_clause_before_lists_and_stops_with_left_clause_fitting() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                ↓class C<T, U>(int value) where T : class, new() where U : class, new() { }↑
                """,
                """
                class C<T, U>(int value)
                    where T : class, new()
                    where U
                        : class,
                        new() { }
                """
            );

    [Test]
    public Task Fix_continues_left_when_both_clause_lines_remain_overlong() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                ↓class C<T, U> where T : class, new() where U : class, new() { }↑
                """,
                """
                class C<T, U>
                    where T
                        : class,
                        new()
                    where U
                        : class,
                        new() { }
                """
            );

    [Test]
    public Task Fix_preserved_inline_spacing_contributes_to_section_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓class C<T>         where T : class { }↑
                """,
                """
                class C<T>
                    where T : class { }
                """
            );

    [Test]
    public Task No_diagnostic_for_exhausted_overlong_constraint_interior() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C<T>
                    where T
                        : System.IDisposable { }
                """
            );

    [Test]
    public Task No_diagnostic_for_completed_member_layout_removing_width_pressure() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C<T> where T : class { void M()
                {
                    return;
                } }
                """
            );

    [Test]
    public Task Fix_empty_primary_constructor_skips_parameter_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓class C<TFirstParameter, TSecondParameter>() where TFirstParameter : struct { }↑
                """,
                """
                class C<
                    TFirstParameter,
                    TSecondParameter
                >()
                    where TFirstParameter
                        : struct { }
                """
            );

    [Test]
    public Task Fix_unconstrained_primary_constructor_parameters_before_type_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓class C<TValue>(int first, int second) { }↑
                """,
                """
                class C<TValue>(
                    int first,
                    int second
                ) { }
                """
            );
}
