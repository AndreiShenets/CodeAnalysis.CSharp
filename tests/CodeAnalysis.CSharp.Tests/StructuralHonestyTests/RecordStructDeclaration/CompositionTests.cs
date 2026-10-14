using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RecordStructDeclaration;

public class CompositionTests
{
    [Test]
    public Task Fix_record_struct_parent_normalizes_nested_record_class_without_exterior_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓ASCA0001↓record struct Outer<T>
                where T : class { ↓record Inner<U>
                where U : class;↑ }↑ class LongTrailingTypeName { }
                """,
                """
                record struct Outer<T>
                    where T : class { record Inner<U>
                    where U : class; } class LongTrailingTypeName { }
                """
            );

    [Test]
    public Task Fix_record_class_parent_normalizes_nested_record_struct_without_exterior_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓ASCA0001↓record Outer<T>
                where T : class { ↓record struct Inner<U>
                where U : class;↑ }↑ class LongTrailingTypeName { }
                """,
                """
                record Outer<T>
                    where T : class { record struct Inner<U>
                    where U : class; } class LongTrailingTypeName { }
                """
            );

    [Test]
    public Task Fix_section_placement_does_not_split_type_parameters_for_enclosing_prefix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .WithFixIterations()
            .VerifyAsync(
                """
                class Outer { ↓record struct R<TFirst, TSecond> where TFirst : class;↑ }
                """,
                """
                class Outer { record struct R<TFirst, TSecond>
                    where TFirst : class; }
                """
            );

    [Test]
    public Task No_diagnostic_for_fitting_record_struct_with_overlong_exterior() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class LongContainingTypeName { record struct R<T> where T : class; } class LongFollowingTypeName { }
                """
            );

    [Test]
    public Task Fix_member_normalization_removes_section_width_pressure_before_measurement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .WithFixIterations()
            .VerifyAsync(
                """
                record struct R<T> where T : class { ↓ASCA0001↓void M() ↓{ return; }↑↑ }
                """,
                """
                record struct R<T> where T : class { void M()
                {
                    return;
                } }
                """
            );

    [Test]
    public Task Fix_reports_members_and_nested_declarations_without_outer_record_diagnostic() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                record struct Outer
                {
                    class Container
                    {
                        ↓record struct Inner<T>
                where T : class;↑

                        ↓ASCA0001↓void M() ↓{ return; }↑↑
                    }

                    int P =>  1;
                }
                """,
                """
                record struct Outer
                {
                    class Container
                    {
                        record struct Inner<T>
                            where T : class;

                        void M()
                        {
                            return;
                        }
                    }

                    int P =>  1;
                }
                """
            );

    [Test]
    public Task Fix_reports_members_under_constrained_record_and_preserves_unsupported_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                record struct R<T> where T : class
                {
                    int P =>

                  1;

                    ↓ASCA0001↓void M() ↓{ return; }↑↑

                    ↓record struct Nested<U>
                where U : class;↑
                }
                """,
                """
                record struct R<T> where T : class
                {
                    int P =>

                  1;

                    void M()
                    {
                        return;
                    }

                    record struct Nested<U>
                        where U : class;
                }
                """
            );

    [Test]
    public Task Fix_normalizes_multiline_lists_and_places_section_after_detached_positional_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓ASCA0001↓record struct R↓<T,
                U>↑
                    ↓(T First,
                U Second)↑ where T : class where U : class;↑
                """,
                """
                record struct R<
                    T,
                    U
                >
                    (
                        T First,
                        U Second
                    )
                    where T : class
                    where U : class;
                """
            );

    [Test]
    public Task Fix_multiline_opaque_constraint_preserves_interior_and_final_exterior_trivia() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓ASCA0001↓record struct R<T> ↓where T : System.Collections.Generic.IEnumerable<

                  int
                  >↑

                 /* exterior */ ;↑
                """,
                """
                record struct R<T>
                    where T
                        : System.Collections.Generic.IEnumerable<

                  int
                  >

                 /* exterior */ ;
                """
            );

    [Test]
    public Task No_diagnostic_for_attributes_outside_header_span_and_multiline_final_exterior() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [System.Obsolete(
                "message")]
            record struct R<T> where T : class /* exterior
             exact */

              ;
            """
        );

    [Test]
    public Task Fix_reconciles_list_after_actual_default_argument_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓ASCA0001↓record struct R<T>↓ASCA0001↓(string Value = nameof↓(T)↑)↑ where T : class;↑
                """,
                """
                record struct R<T>(
                    string Value = nameof(
                        T
                    )
                )
                    where T : class;
                """
            );
}
