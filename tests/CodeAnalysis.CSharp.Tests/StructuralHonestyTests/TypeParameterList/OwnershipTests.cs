using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterList;

public class OwnershipTests
{
    [Test]
    public Task Fix_attribute_interior_triggers_expansion_without_subtree_shift() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<[A(
                  1)] T>
                { }

                class AAttribute : System.Attribute
                {
                    public AAttribute(int value)
                    { }
                }↑
                """,
                """
                class C<
                    [
                        A(
                  1)
                    ]
                    T
                >
                { }

                class AAttribute : System.Attribute
                {
                    public AAttribute(int value)
                    { }
                }
                """
            );

    [Test]
    public Task Fix_delegated_variance_comment_break_triggers_expansion_without_interior_edits() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<in /* delegated
                 exact

                   interior */ T>
                { }↑
                """,
                """
                interface I<
                    in /* delegated
                 exact

                   interior */ T
                >
                { }
                """
            );

    [Test]
    public Task Fix_composes_attribute_boundaries_preserving_exterior_grouping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<[A]

                   [A]
                 /* entry interior */
                T,
                U>
                { }

                [System.AttributeUsage(System.AttributeTargets.GenericParameter, AllowMultiple = true)]
                class AAttribute : System.Attribute { }↑
                """,
                """
                class C<
                    [A]

                    [A]
                    /* entry interior */
                    T,
                    U
                >
                { }

                [System.AttributeUsage(System.AttributeTargets.GenericParameter, AllowMultiple = true)]
                class AAttribute : System.Attribute { }
                """
            );

    [Test]
    public Task No_diagnostic_for_canonical_list_with_irregular_delegated_entry() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I<
                in

             /* opaque */ T,
                out U
            >
            { }
            """
        );

    [Test]
    public Task No_diagnostic_for_multiline_content_outside_delimiter_span() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            /* preceding
             multiline */
            class C<T, U>
                where T : class
                where U : class
            {
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_inline_comments_without_physical_breaks() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I< /* opener */ in /* variance */ T, out U /* end */ >
            { }
            """
        );

    [Test]
    public Task Fix_class_normalizes_section_gap_preserving_documentation_attributes_and_siblings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                /// <summary>Preserved documentation.</summary>
                ↓[System.Obsolete]
                class C /* name */  <T,
                U>  /* exterior */

                    where T : class
                { }


                class Sibling { }↑
                """,
                """
                /// <summary>Preserved documentation.</summary>
                [System.Obsolete]
                class C /* name */  <
                    T,
                    U
                >  /* exterior */
                    where T : class
                { }


                class Sibling { }
                """
            );

    [Test]
    public Task Fix_preserves_detached_opener_gap_and_protective_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C

                    /* parent-owned */
                    <T,
                U>
                { }↑
                """,
                """
                class C

                    /* parent-owned */
                    <
                        T,
                        U
                    >
                { }
                """
            );

    [Test]
    public Task Fix_uses_structural_level_beneath_irregular_parent_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class Outer
                {
                 class Nested<T,
                U>
                    { }
                }↑
                """,
                """
                class Outer
                {
                 class Nested<
                        T,
                        U
                    >
                    { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_parent_owned_detached_opener_indentation() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
              <
                    T,
                    U
                >
            { }
            """
        );

    [Test]
    public Task Fix_supplied_type_arguments_preserve_exterior_base_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C : System.Collections.Generic.Dictionary<
                int,
                         string>
                { }↑
                """,
                """
                class C : System.Collections.Generic.Dictionary<
                    int,
                    string
                >
                { }
                """
            );

    [Test]
    public Task Fix_attached_type_parameters_and_return_type_use_structural_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate System.Collections.Generic.Dictionary<
                 int,
                          string> D<T,
                U>();↑
                """,
                """
                delegate System.Collections.Generic.Dictionary<
                    int,
                    string
                > D<
                        T,
                        U
                    >();
                """
            );

    [Test]
    public Task Fix_declared_attribute_boundaries_outside_delimiters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete(
                    "outside")]
                class C<T, U>
                { }↑
                """,
                """
                [
                    System.Obsolete(
                    "outside")
                ]
                class C<T, U>
                { }
                """
            );
}
