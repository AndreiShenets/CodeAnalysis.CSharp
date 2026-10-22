using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.InterfaceDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public Task No_diagnostic_for_one_fitting_inline_clause() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I<out T> where T : class { }
            """
        );

    [Test]
    public Task No_diagnostic_for_two_fitting_inline_clauses() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I<in T, out U> where T : class where U : class { }
            """
        );

    [Test]
    public Task No_diagnostic_for_aligned_multiline_section() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I<T, U, V>
                where T : class
                where U : struct
                where V
                    : class,
                    new()
            { }
            """
        );

    [Test]
    public Task Diagnostic_for_single_misindented_clause_covers_interface() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓interface I<T>
            where T : class
            { }↑
            """
        );

    [Test]
    public Task Fix_three_short_clauses_expand_as_one_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<T, U, V> where T : class where U : struct where V : class { }↑
                """,
                """
                interface I<T, U, V>
                    where T : class
                    where U : struct
                    where V : class { }
                """
            );

    [Test]
    public Task Fix_mixed_inline_and_separated_clauses_expand_together() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<T, U> where T : class
                    where U : struct { }↑
                """,
                """
                interface I<T, U>
                    where T : class
                    where U : struct { }
                """
            );

    [Test]
    public Task Fix_sibling_attached_to_canonical_continuation_uses_section_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<T, U>
                    where T
                        : class,
                        new() where U : class,
                new()
                { }↑
                """,
                """
                interface I<T, U>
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
    public Task Fix_nested_continued_name_sets_shared_clause_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class Outer
                {
                    public interface
                        I<T, U> where T : class,
                new() where U : struct
                    { }
                }↑
                """,
                """
                class Outer
                {
                    public interface
                        I<T, U>
                            where T
                                : class,
                                new()
                            where U : struct
                    { }
                }
                """
            );

    [Test]
    public Task Fix_continued_header_uses_name_baseline_without_rewriting_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓public
                  interface I<T> where T : class { }↑
                """,
                """
                public
                  interface I<T>
                        where T : class { }
                """
            );

    [Test]
    public Task Fix_multiline_inherited_interface_header_composes_base_list_and_preserves_type_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<T> : System.Collections.Generic.IEnumerable<
                  T

                 >, System.IDisposable where T : class { }↑
                """,
                """
                interface I<T> : System.Collections.Generic.IEnumerable<
                  T

                 >,
                    System.IDisposable
                    where T : class { }
                """
            );

    [Test]
    public Task Fix_delegated_multiline_constraint_preserves_its_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<T, U> where T : System.Collections.Generic.IEnumerable<
                  int

                 > where U : class { }↑
                """,
                """
                interface I<T, U>
                    where T
                        : System.Collections.Generic.IEnumerable<
                  int

                 >
                    where U : class { }
                """
            );

    [Test]
    public Task Fix_section_width_stops_before_clause_and_type_parameter_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓interface I<T, U> where T : class where U : class, System.IDisposable, new() { }↑
                """,
                """
                interface I<T, U>
                    where T : class
                    where U : class, System.IDisposable, new() { }
                """
            );

    [Test]
    public Task Fix_single_clause_start_is_discovered_by_interface_host() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<T>
                where T : class
                { }↑
                """,
                """
                interface I<T>
                    where T : class
                { }
                """
            );
}
