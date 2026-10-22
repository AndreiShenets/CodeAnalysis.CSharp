using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ClassDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class CompositionTests
{
    [Test]
    public Task Fix_required_parameter_layout_precedes_type_parameter_descendant_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class A : System.Attribute { public A(string value) { } }
                class C<[A(nameof(System.String.Empty))] T>(int first,
                int second) where T : class { }↑
                """,
                """
                class A : System.Attribute { public A(string value) { } }
                class C<[A(nameof(System.String.Empty))] T>(
                    int first,
                    int second
                )
                    where T : class { }
                """
            );

    [Test]
    public Task Fix_nested_continued_name_uses_structural_section_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class Outer
                {
                    public class
                 C<T, U> where T : class where U : class { }
                }↑
                """,
                """
                class Outer
                {
                    public class
                 C<T, U>
                            where T : class
                            where U : class { }
                }
                """
            );

    [Test]
    public Task Fix_observes_multiline_base_list_without_reformatting_it() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class B<T> { }
                class C<T, U> : B<
                  T
                  > where T : class where U : struct

                 { }↑
                """,
                """
                class B<T> { }
                class C<T, U> : B<
                  T
                  >
                    where T : class
                    where U : struct

                 { }
                """
            );

    [Test]
    public Task Fix_primary_constructor_and_base_list_header_composition() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class B { public B(int value) { } }
                class C<T>(int value,
                int other) : B(value) where T : class { }↑
                """,
                """
                class B { public B(int value) { } }
                class C<T>(
                    int value,
                    int other
                ) : B(value)
                    where T : class { }
                """
            );

    [Test]
    public Task Fix_detached_primary_constructor_opener_remains_detached() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T>
                    (int value) where T : class { }↑
                """,
                """
                class C<T>
                    (int value)
                    where T : class { }
                """
            );

    [Test]
    public Task Fix_type_parameter_normalization_precedes_section_and_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓class C<T,
                U> where T : class where U : class { }↑
                """,
                """
                class C<
                    T,
                    U
                >
                    where T : class
                    where U : class { }
                """
            );

    [Test]
    public Task Fix_delegated_multiline_constraint_preserves_interior_and_aligns_sibling() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U> where T : System.Collections.Generic.IEnumerable<

                  int
                  > where U : class { }↑
                """,
                """
                class C<T, U>
                    where T
                        : System.Collections.Generic.IEnumerable<

                  int
                  >
                    where U : class { }
                """
            );

    [Test]
    public Task Fix_clause_joining_and_placement_preserve_exterior_body_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T> where T
                :

                class, new() /* exterior */ { }↑
                """,
                """
                class C<T>
                    where T
                        : class,
                        new() /* exterior */ { }
                """
            );

    [Test]
    public Task Fix_supported_descendants_remain_reachable_under_unconstrained_class() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                int field;
                    int P =>
                field;
                    void M() { return; }
                    class Nested<T> where T : class,
                new() { }
                }↑
                """,
                """
                class C
                {
                int field;
                    int P =>
                field;
                    void M()
                    {
                        return;
                    }
                    class Nested<T>
                        where T
                            : class,
                            new() { }
                }
                """
            );
}
