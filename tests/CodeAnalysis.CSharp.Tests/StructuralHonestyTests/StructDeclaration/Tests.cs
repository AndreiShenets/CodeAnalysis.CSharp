using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.StructDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public Task No_diagnostic_for_canonical_supported_method_under_unconstrained_struct() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            struct S
            {
                void M()
                {
                    return;
                }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_fitting_one_clause() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            struct S<T> where T : class, System.IDisposable, new() { }
            """
        );

    [Test]
    public Task No_diagnostic_for_fitting_two_clauses() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            struct S<T, U> where T : class where U : struct { }
            """
        );

    [Test]
    public Task No_diagnostic_for_aligned_section() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            struct S<T, U>
                where T : class
                where U
                    : class,
                    new()
            { }
            """
        );

    [Test]
    public Task Diagnostic_for_single_parent_only_clause_start() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓struct S<T>
            where T : class
            { }↑
            """
        );

    [Test]
    public Task Fix_more_than_two_clauses_for_count_without_expanding_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓struct S<T, U, V> where T : class where U : struct where V : class { }↑
                """,
                """
                struct S<T, U, V>
                    where T : class
                    where U : struct
                    where V : class { }
                """
            );

    [Test]
    public Task Fix_mixed_authored_clause_starts_as_whole_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓struct S<T, U> where T : class
                where U : struct { }↑
                """,
                """
                struct S<T, U>
                    where T : class
                    where U : struct { }
                """
            );

    [Test]
    public Task Fix_multiline_implemented_interface_header_composes_base_entry_and_constraint_starts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓struct S<T> :
                  I<T> where T : class { }
                interface I<T> { }↑
                """,
                """
                struct S<T> :
                    I<T>
                    where T : class { }
                interface I<T> { }
                """
            );

    [Test]
    public Task Fix_continued_struct_name_uses_structural_baseline_without_rewriting_modifiers() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓public readonly ref
                  struct S<T> where T : class { }↑
                """,
                """
                public readonly ref
                  struct S<T>
                        where T : class { }
                """
            );

    [Test]
    public Task Fix_multiline_attribute_preserves_inline_struct_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete(
                  "preserved")] struct S<T> where T : class { }↑
                """,
                """
                [
                    System.Obsolete(
                  "preserved")
                ]
                struct S<T> where T : class { }
                """
            );

    [Test]
    public Task No_diagnostic_for_primary_constructor_and_implemented_interface() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            readonly struct S<T>(T value) : I<T> where T : class
            {
                public T Value => value;
            }
            interface I<T> { }
            """
        );

    [Test]
    public Task No_diagnostic_for_short_unconstrained_struct_preserves_unrelated_layout() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            public
              partial struct S
               {
                  public int Field
                ;
               }
            """
        );

    [Test]
    public Task Diagnostic_for_partial_constructor_definition_in_struct() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓partial struct S
            {
                public partial S()
                    ;
                public partial S() { }
            }↑
            """
        );

    [Test]
    public Task Fix_single_clause_parent_only_indentation_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓struct S<T>
                where T : class
                { }↑
                """,
                """
                struct S<T>
                    where T : class
                { }
                """
            );
}
