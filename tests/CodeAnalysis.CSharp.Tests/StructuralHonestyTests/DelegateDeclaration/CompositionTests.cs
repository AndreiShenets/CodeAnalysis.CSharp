using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.DelegateDeclaration;

public class CompositionTests
{
    [Test]
    [Skip("Delegate width cooperation with a containing declaration's same-line prefix needs specification under scoped ownership. Revisit expected output and remove this skip when specified; do not borrow an earlier syntax snapshot.")]
    public Task Fix_full_line_prefix_survives_required_parameter_normalization_before_generic_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓class Container { delegate void D<TFirstName, TSecondName>(TFirstName first,
                TSecondName second) where TFirstName : class; }↑
                """,
                """
                class Container { delegate void D<
                    TFirstName,
                    TSecondName
                >(
                    TFirstName first,
                    TSecondName second
                )
                    where TFirstName : class; }
                """
            );

    [Test]
    [Skip("Delegate width cooperation with a following declaration needs specification under scoped ownership. Revisit expected output and remove this skip when specified; do not borrow an earlier syntax snapshot.")]
    public Task Fix_full_line_suffix_survives_required_section_normalization_before_clause_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓delegate void D<T>()
                where T : class; delegate void E();↑
                """,
                """
                delegate void D<T>()
                    where T
                        : class; delegate void E();
                """
            );

    [Test]
    [Skip("Delegate width cooperation with a following declaration needs specification under scoped ownership. Revisit expected output and remove this skip when specified; do not borrow an earlier syntax snapshot.")]
    public Task Fix_full_line_external_suffix_survives_unchanged_child_visits() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓delegate void D(int value); delegate void E();↑
                """,
                """
                delegate void D(
                    int value
                ); delegate void E();
                """
            );

    [Test]
    [Skip("Delegate width cooperation with a containing declaration's same-line prefix needs specification under scoped ownership. Revisit expected output and remove this skip when specified; do not borrow an earlier syntax snapshot.")]
    public Task Fix_full_line_external_prefix_survives_required_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓class Container { delegate void D<T>(T value)
                where T : class; }↑
                """,
                """
                class Container { delegate void D<T>(
                    T value
                )
                    where T : class; }
                """
            );

    [Test]
    public Task Fix_nested_continued_name_uses_structural_section_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓namespace N
                {
                    class C
                    {
                        public delegate void
                  D<T, U>() where T : class,
                new() where U : class;
                    }
                }↑
                """,
                """
                namespace N
                {
                    class C
                    {
                        public delegate void
                  D<T, U>()
                                where T
                                    : class,
                                    new()
                                where U : class;
                    }
                }
                """
            );

    [Test]
    public Task Fix_multiline_return_type_preserves_opaque_interior_and_header_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate System.Collections.Generic.IEnumerable<
                  T
                  > D<T>() where T : class;↑
                """,
                """
                delegate System.Collections.Generic.IEnumerable<
                  T
                  > D<T>()
                        where T : class;
                """
            );

    [Test]
    public Task Fix_multiline_constraint_preserves_individual_type_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T, U>() where T : System.Collections.Generic.IEnumerable<
                  int

                  > where U : class;↑
                """,
                """
                delegate void D<T, U>()
                    where T
                        : System.Collections.Generic.IEnumerable<
                  int

                  >
                    where U : class;
                """
            );

    [Test]
    public Task Fix_required_lists_and_variant_parameters_before_section_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓delegate U D<in T,
                out U>(T first,
                T second) where T : class where U : class;↑
                """,
                """
                delegate U D<
                    in T,
                    out U
                >(
                    T first,
                    T second
                )
                    where T : class
                    where U : class;
                """
            );

    [Test]
    public Task Fix_detached_openers_remain_detached_with_flat_continuation_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D
                  <T,
                U>
                  (T first,
                U second) where T : class;↑
                """,
                """
                delegate void D
                  <
                        T,
                        U
                    >
                  (
                        T first,
                        U second
                    )
                    where T : class;
                """
            );

    [Test]
    public Task Fix_multiline_attribute_preserves_inline_delegate_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete(
                    "message")]
                delegate void D<T>() where T : class;↑
                """,
                """
                [
                    System.Obsolete(
                    "message")
                ]
                delegate void D<T>() where T : class;
                """
            );

    [Test]
    public Task Fix_section_separates_attribute_and_preserves_documentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                /// <summary>Delegate documentation.</summary>
                ↓[System.Obsolete] delegate void D<T>()
                where T : class;

                delegate void Next();↑
                """,
                """
                /// <summary>Delegate documentation.</summary>
                [System.Obsolete]
                delegate void D<T>()
                    where T : class;

                delegate void Next();
                """
            );

    [Test]
    public Task Fix_clause_owned_join_settles_before_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓delegate void D<T>(T value) where T
                    :

                class;↑
                """,
                """
                delegate void D<T>(T value)
                    where T
                        : class;
                """
            );

    [Test]
    public Task Fix_ref_child_normalization_precedes_section_classification() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate ref /* return
                  exact */ readonly T D<T>() where T : class;↑
                """,
                """
                delegate ref /* return
                  exact */
                    readonly T D<T>()
                        where T : class;
                """
            );

    [Test]
    public Task Fix_unconstrained_delegate_traverses_parameter_and_type_parameter_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<[A(nameof(
                System.String))] T>([A(nameof(
                System.String))] string value);

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }↑
                """,
                """
                delegate void D<
                    [
                        A(nameof(
                            System.String
                        ))
                    ]
                    T
                >(
                    [
                        A(nameof(
                            System.String
                        ))
                    ]
                    string value
                );

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """
            );

    [Test]
    public Task Fix_actual_parameter_child_expansion_reconciles_list_and_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                ↓delegate void D<T>(string value = nameof(System.String)) where T : class;↑
                """,
                """
                delegate void D<T>(
                    string value = nameof(
                        System.String
                    )
                )
                    where T : class;
                """
            );
}
