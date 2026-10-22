using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RecordDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class CompositionTests
{
    [Test]
    public Task Fix_primary_base_arguments_reconcile_section_before_width_fallbacks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(48)
            .VerifyAsync(
                """
                ↓record B(int X, int Y);

                record R<T>(int X, int Y) : B(X,
                Y) where T : class;↑
                """,
                """
                record B(int X, int Y);

                record R<T>(int X, int Y) : B(
                    X,
                    Y
                )
                    where T : class;
                """
            );

    [Test]
    public Task Fix_clause_colon_move_enables_join_before_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓record C<T> where T :
                class,
                new();↑
                """,
                """
                record C<T>
                    where T
                        : class,
                        new();
                """
            );

    [Test]
    public Task Fix_multiline_record_class_prefix_uses_name_continuation_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record
                    class C<T> where T : class;↑
                """,
                """
                record
                    class C<T>
                        where T : class;
                """
            );

    [Test]
    public Task Fix_sibling_attached_to_canonical_constraint_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record class C<T, U>
                    where T
                        : class,
                        new() where U : class,
                new();↑
                """,
                """
                record class C<T, U>
                    where T
                        : class,
                        new()
                    where U
                        : class,
                        new();
                """
            );

    [Test]
    public Task Fix_required_positional_list_normalization_expands_section_only() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record C<T>(int first,
                int second) where T : class { }↑
                """,
                """
                record C<T>(
                    int first,
                    int second
                )
                    where T : class { }
                """
            );

    [Test]
    public Task Fix_three_fitting_clauses_expand_without_expanding_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record C<T, U, V> where T : class where U : class where V : class;↑
                """,
                """
                record C<T, U, V>
                    where T : class
                    where U : class
                    where V : class;
                """
            );

    [Test]
    public Task Fix_nested_continued_name_establishes_section_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class Outer
                {
                    public record class
                        C<T, U> where T : class where U : class;
                }↑
                """,
                """
                class Outer
                {
                    public record class
                        C<T, U>
                            where T : class
                            where U : class;
                }
                """
            );

    [Test]
    public Task Fix_base_list_header_and_final_boundary_remain_unrelated() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record B(int Value);

                record C<T>(int Value)
                      : B(  Value  ) where T : class

                  { }
                ;↑
                """,
                """
                record B(int Value);

                record C<T>(int Value)
                      : B(  Value  )
                    where T : class

                  { }
                ;
                """
            );

    [Test]
    public Task Fix_opaque_constraint_interior_is_not_reindented() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record C<T> where T : System.Collections.Generic.IEnumerable<
                  int

                  >;↑
                """,
                """
                record C<T>
                    where T
                        : System.Collections.Generic.IEnumerable<
                  int

                  >;
                """
            );
}
