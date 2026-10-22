using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ClassDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public Task No_diagnostic_for_fitting_inline_sections() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C<T> where T : class, System.IDisposable, new() { }
            class D<T, U> where T : class where U : struct { }
            class E { }
            """
        );

    [Test]
    public Task No_diagnostic_for_aligned_nested_section() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class Outer
            {
                class C<T, U>
                    where T : class
                    where U
                        : class,
                        new()
                { }
            }
            """
        );

    [Test]
    public Task Fix_multiline_attribute_preserves_inline_class_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete(
                "unchanged")]
                class C<T> where T : class { }↑
                """,
                """
                [
                    System.Obsolete(
                "unchanged")
                ]
                class C<T> where T : class { }
                """
            );

    [Test]
    public Task Diagnostic_for_parent_only_single_clause_violation() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓class C<T>
            where T : class
            { }↑
            """
        );

    [Test]
    public Task Fix_three_fitting_clauses_as_one_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U, V> where T : class where U : class where V : class { }↑
                """,
                """
                class C<T, U, V>
                    where T : class
                    where U : class
                    where V : class { }
                """
            );

    [Test]
    public Task Fix_mixed_clause_starts_expand_the_whole_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U> where T : class
                    where U : class { }↑
                """,
                """
                class C<T, U>
                    where T : class
                    where U : class { }
                """
            );

    [Test]
    public Task Fix_sibling_start_on_canonical_constraint_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U>
                    where T
                        : class,
                        new() where U : class,
                new()
                { }↑
                """,
                """
                class C<T, U>
                    where T
                        : class,
                        new()
                    where U
                        : class,
                        new()
                { }
                """
            );

    [Test]
    public Task Fix_parameter_attribute_exterior_reconciles_list_and_section_without_nameof_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                ↓class A : System.Attribute { public A(string value) { } }
                class C<T>([A(nameof(System.String.Empty))] int value) where T : class { }↑
                """,
                """
                class A : System.Attribute { public A(string value) { } }
                class C<T>(
                    [A(nameof(System.String.Empty))]
                    int value
                )
                    where T : class { }
                """
            );

    [Test]
    public Task Fix_type_parameters_after_parameter_fallback_is_exhausted() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓class C<TFirstParameter, TSecondParameter>(int value) where TFirstParameter : class { }↑
                """,
                """
                class C<
                    TFirstParameter,
                    TSecondParameter
                >(
                    int value
                )
                    where TFirstParameter : class { }
                """
            );

    [Test]
    public Task Fix_primary_constructor_parameters_before_type_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓class C<TValue>(int first, int second) where TValue : struct { }↑
                """,
                """
                class C<TValue>(
                    int first,
                    int second
                )
                    where TValue : struct { }
                """
            );

    [Test]
    public Task Fix_completed_member_formatting_removes_section_width_pressure() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C<T> where T : class { void M() { return; } }↑
                """,
                """
                class C<T> where T : class { void M()
                {
                    return;
                } }
                """
            );

    [Test]
    public Task Fix_section_width_before_type_parameter_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓class C<T, U> where T : class where U : class { }↑
                """,
                """
                class C<T, U>
                    where T : class
                    where U : class { }
                """
            );

    [Test]
    public Task Fix_single_clause_start_through_class_host() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T>
                where T : class
                { }↑
                """,
                """
                class C<T>
                    where T : class
                { }
                """
            );
}
