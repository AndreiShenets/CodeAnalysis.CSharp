using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RecordDeclaration;

public class TraversalTests
{
    [Test]
    public Task Fix_unconstrained_positional_list_reconciles_actual_descendant_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                record C↓ASCA0001↓([A(nameof↓(System.String)↑)] int Value)↑;

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """,
                """
                record C(
                    [A(nameof(
                        System.String
                    ))] int Value
                );

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """
            );

    [Test]
    public Task Fix_unconstrained_type_parameter_list_reconciles_actual_descendant_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                record C↓ASCA0001↓<[A(nameof↓(System.String)↑)] T>↑;

                class AAttribute : System.Attribute
                {
                    public AAttribute(
                        string value
                    )
                    { }
                }
                """,
                """
                record C<
                    [A(nameof(
                        System.String
                    ))] T
                >;

                class AAttribute : System.Attribute
                {
                    public AAttribute(
                        string value
                    )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_reports_members_and_nested_declarations_without_outer_record_diagnostic() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                record C
                {
                    ↓ASCA0001↓void M() ↓{ return; }↑↑

                    ↓record Nested<T>
                where T : class;↑

                    int P
                      => 1;
                }
                """,
                """
                record C
                {
                    void M()
                    {
                        return;
                    }

                    record Nested<T>
                        where T : class;

                    int P
                      => 1;
                }
                """
            );

    [Test]
    public Task Fix_member_changes_remove_section_width_pressure_before_fallbacks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                record C<T> where T : class { ↓ASCA0001↓void M() ↓{ System.GC.KeepAlive(1); }↑↑ }
                """,
                """
                record C<T> where T : class { void M()
                {
                    System.GC.KeepAlive(1);
                } }
                """
            );

    [Test]
    public Task Fix_type_parameter_attribute_descendants_remain_reachable() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓ASCA0001↓record C↓ASCA0001↓<[A(nameof↓(
                System.String)↑)] T>↑ where T : class;↑

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """,
                """
                record C<
                    [A(nameof(
                        System.String
                    ))] T
                >
                    where T : class;

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """
            );
}
