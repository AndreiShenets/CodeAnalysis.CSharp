using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RecordStructDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public Task No_diagnostic_for_one_inline_clause_in_nonpositional_body_form() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            record struct R<T> where T : class { }
            """
        );

    [Test]
    public Task No_diagnostic_for_two_inline_clauses_in_readonly_positional_semicolon_form() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            readonly record struct R<T, U>(T Value) where T : class where U : struct;
            """
        );

    [Test]
    public Task No_diagnostic_for_aligned_clauses_after_interface_header() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I { }
            readonly record struct R<T, U>(T Value) : I
                where T : class
                where U : struct
            { }
            """
        );

    [Test]
    public Task Diagnostic_for_parent_only_single_clause_placement() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓record struct R<T>
            where T : class;↑
            """
        );

    [Test]
    public Task Fix_count_trigger_preserves_fitting_clause_interiors_and_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T, U, V> where T : class where U : struct where V : class  { }↑
                """,
                """
                record struct R<T, U, V>
                    where T : class
                    where U : struct
                    where V : class  { }
                """
            );

    [Test]
    public Task Fix_readonly_positional_interface_header_preserves_other_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I { }
                /// <summary>Record documentation.</summary>
                [System.Obsolete] readonly record struct R<T>(T Value)

                  : I where T : class  { }
                  ;↑
                """,
                """
                interface I { }
                /// <summary>Record documentation.</summary>
                [System.Obsolete]
                readonly record struct R<T>(T Value)

                  : I
                    where T : class  { }
                  ;
                """
            );

    [Test]
    public Task Fix_nested_continued_name_uses_name_baseline_without_correcting_unrelated_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓namespace N
                {
                    class Outer
                    {
                        public record struct
                R<T, U> where T : class where U : struct;
                    }
                }↑
                """,
                """
                namespace N
                {
                    class Outer
                    {
                        public record struct
                R<T, U>
                                where T : class
                                where U : struct;
                    }
                }
                """
            );

    [Test]
    public Task Fix_mixed_inline_and_separated_siblings_as_one_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T, U> where T : class
                    where U : class;↑
                """,
                """
                record struct R<T, U>
                    where T : class
                    where U : class;
                """
            );

    [Test]
    public Task Fix_type_parameters_last_after_positional_parameter_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<TFirstParameter, TSecondParameter>(TFirstParameter First, TSecondParameter Second) where TFirstParameter : class;↑
                """,
                """
                record struct R<
                    TFirstParameter,
                    TSecondParameter
                >(
                    TFirstParameter First,
                    TSecondParameter Second
                )
                    where TFirstParameter : class;
                """
            );

    [Test]
    public Task Fix_positional_parameters_after_section_and_clause_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T, U>(T FirstValue, U SecondValue) where T : class where U : class, System.IDisposable, new();↑
                """,
                """
                record struct R<T, U>(
                    T FirstValue,
                    U SecondValue
                )
                    where T : class
                    where U
                        : class,
                        System.IDisposable,
                        new();
                """
            );

    [Test]
    public Task Fix_only_overlong_rightmost_clause_after_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T, U>(T Value) where T : class where U : class, System.IDisposable, new();↑
                """,
                """
                record struct R<T, U>(T Value)
                    where T : class
                    where U
                        : class,
                        System.IDisposable,
                        new();
                """
            );

    [Test]
    public Task Fix_sibling_attached_to_canonical_constraint_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T, U>
                    where T
                        : class,
                        new() where U : class,
                new();↑
                """,
                """
                record struct R<T, U>
                    where T
                        : class,
                        new()
                    where U
                        : class,
                        new();
                """
            );

    [Test]
    public Task Fix_section_width_before_positional_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T>(T Value) where T : class;↑
                """,
                """
                record struct R<T>(T Value)
                    where T : class;
                """
            );

    [Test]
    public Task Fix_single_clause_start_through_record_struct_host() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T>
                where T : class;↑
                """,
                """
                record struct R<T>
                    where T : class;
                """
            );
}
