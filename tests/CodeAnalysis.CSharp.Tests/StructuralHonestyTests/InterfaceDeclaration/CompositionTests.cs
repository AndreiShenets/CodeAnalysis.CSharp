using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.InterfaceDeclaration;

public class CompositionTests
{
    [Test]
    public Task Fix_attribute_descendant_width_reconciles_type_parameters_before_section_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(55)
            .VerifyAsync(
                """
                ↓ASCA0001↓interface I↓ASCA0001↓<[A(nameof↓(System.String)↑)] T>↑ where T : class { }↑

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """,
                """
                interface I<
                    [A(nameof(
                        System.String
                    ))] T
                >
                    where T : class { }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """
            );

    [Test]
    public Task Fix_detached_type_parameter_list_keeps_section_at_name_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓ASCA0001↓interface I
                    ↓<in T,
                out U>↑ where T : class where U : class { }↑
                """,
                """
                interface I
                    <
                        in T,
                        out U
                    >
                    where T : class
                    where U : class { }
                """
            );

    [Test]
    public Task Fix_variant_multiline_list_and_constrained_member_compose_under_interface_root() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓ASCA0001↓interface I↓<in T,
                out U>↑ : System.IDisposable where T : class where U : class
                {
                    ↓ASCA0001↓V M<V>()
                ↓where V : class,
                new()↑;↑
                }↑
                """,
                """
                interface I<
                    in T,
                    out U
                > : System.IDisposable
                    where T : class
                    where U : class
                {
                    V M<V>()
                        where V
                            : class,
                            new();
                }
                """
            );

    [Test]
    public Task Fix_unconstrained_interface_retains_supported_member_traversal() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                interface I
                {
                    void M↓(int first,
                int second)↑;
                    int P { get; }
                }
                """,
                """
                interface I
                {
                    void M(
                        int first,
                        int second
                    );
                    int P { get; }
                }
                """
            );

    [Test]
    public Task Fix_nested_interface_reports_without_outer_interface_diagnostic() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                interface Outer
                {
                    ↓interface Inner<T>
                where T : class
                    { }↑
                }
                """,
                """
                interface Outer
                {
                    interface Inner<T>
                        where T : class
                    { }
                }
                """
            );

    [Test]
    public Task Fix_type_parameter_attribute_descendant_retains_traversal() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓ASCA0001↓interface I↓ASCA0001↓<[A(nameof↓(
                System.String)↑)] T>↑ where T : class { }↑

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """,
                """
                interface I<
                    [A(nameof(
                        System.String
                    ))] T
                >
                    where T : class { }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """
            );

    [Test]
    public Task Fix_section_preserves_documentation_attributes_and_unrelated_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                /// <summary>Exact exterior.</summary>
                ↓[System.Obsolete] interface I<T>
                where T : class /* final
                 exact */


                  {
                    int P  {get;}
                  }↑


                interface Next { }
                """,
                """
                /// <summary>Exact exterior.</summary>
                [System.Obsolete] interface I<T>
                    where T : class /* final
                 exact */


                  {
                    int P  {get;}
                  }


                interface Next { }
                """
            );

    [Test]
    public Task No_diagnostic_for_multiline_attributes_outside_inline_header() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [System.Obsolete(
              "exact"
            )] interface I<T> where T : class { }
            """
        );

    [Test]
    public Task Fix_member_normalization_removes_section_width_pressure() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                interface I<T> where T : class { void M↓(int firstParameter,
                int secondParameter)↑; }
                """,
                """
                interface I<T> where T : class { void M(
                    int firstParameter,
                    int secondParameter
                ); }
                """
            );
}
