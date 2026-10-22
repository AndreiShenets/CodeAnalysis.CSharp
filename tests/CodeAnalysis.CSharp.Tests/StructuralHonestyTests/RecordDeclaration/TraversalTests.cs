using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RecordDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class TraversalTests
{
    [Test]
    public Task Fix_unconstrained_positional_list_reconciles_attribute_exterior_without_nameof_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓record C([A(nameof(System.String))] int Value);

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }↑
                """,
                """
                record C(
                    [A(nameof(System.String))]
                    int Value
                );

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """
            );

    [Test]
    public Task Fix_unconstrained_type_parameter_list_reconciles_attribute_exterior_without_nameof_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓record C<[A(nameof(System.String))] T>;

                class AAttribute : System.Attribute
                {
                    public AAttribute(
                        string value
                    )
                    { }
                }↑
                """,
                """
                record C<
                    [A(nameof(System.String))]
                    T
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
    public Task Fix_supported_members_and_nested_declarations_remain_reachable_under_unconstrained_record() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record C
                {
                    void M() { return; }

                    record Nested<T>
                where T : class;

                    int P
                      => 1;
                }↑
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
                ↓record C<T> where T : class { void M() { System.GC.KeepAlive(1); } }↑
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
                ↓record C<[A(nameof(
                System.String))] T> where T : class;

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }↑
                """,
                """
                record C<
                    [
                        A(nameof(
                            System.String
                        ))
                    ]
                    T
                >
                    where T : class;

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """
            );
}
