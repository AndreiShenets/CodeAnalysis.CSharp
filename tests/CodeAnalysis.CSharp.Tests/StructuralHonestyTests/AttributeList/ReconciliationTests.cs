using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.AttributeList;

public class ReconciliationTests
{
    [Test]
    public Task Fix_lambda_attribute_retains_field_prefix_after_exterior_correction() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓delegate int ValueFactoryFunc();
                class C
                {
                    ValueFactoryFunc f = [System.Obsolete]
                () => 0;
                }↑
                """,
                """
                delegate int ValueFactoryFunc();
                class C
                {
                    ValueFactoryFunc f = [
                        System.Obsolete
                    ]
                    () => 0;
                }
                """
            );

    [Test]
    public Task Fix_lambda_attribute_stays_compact_at_field_line_limit_after_exterior_correction() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(42)
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Func<int> f = [System.Obsolete]
                () => 0;
                }↑
                """,
                """
                class C
                {
                    System.Func<int> f = [System.Obsolete]
                    () => 0;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_compact_lambda_attribute_below_field_line_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(43)
            .VerifyAsync(
                """
                class C
                {
                    System.Func<int> f = [System.Obsolete]
                    () => 0;
                }
                """
            );

    [Test]
    public Task Fix_lambda_attribute_measures_field_after_field_attribute_separation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(42)
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] System.Func<int> f = [System.Obsolete]
                () => 0;
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    System.Func<int> f = [System.Obsolete]
                    () => 0;
                }
                """
            );

    [Test]
    public Task Fix_lambda_attribute_includes_field_modifier_in_overlong_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(48)
            .VerifyAsync(
                """
                ↓delegate int ValueFactoryFunc();
                class C
                {
                    static ValueFactoryFunc f = [System.Obsolete]
                () => 0;
                }↑
                """,
                """
                delegate int ValueFactoryFunc();
                class C
                {
                    static ValueFactoryFunc f = [
                        System.Obsolete
                    ]
                    () => 0;
                }
                """
            );

    [Test]
    public Task Fix_indexer_parameter_retains_current_prefix_after_exterior_correction() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                ↓using System.Runtime.InteropServices;
                class C
                {
                    int this[[In, Out]
                int i] => i;
                }↑
                """,
                """
                using System.Runtime.InteropServices;
                class C
                {
                    int this[[
                        In,
                        Out
                    ]
                    int i] => i;
                }
                """
            );

    [Test]
    public Task Fix_method_leading_indentation_before_attribute_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                                        [System.Obsolete] void M() { }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete] void M() { }
                }
                """
            );

    [Test]
    public Task Fix_containing_list_placement_precedes_attribute_descendant_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(34)
            .VerifyAsync(
                """
                ↓struct S<[A(nameof(System.String))] T> { }
                class AAttribute : System.Attribute
                {
                    public AAttribute(string s)
                    { }
                }↑
                """,
                """
                struct S<
                    [A(nameof(System.String))]
                    T
                > { }
                class AAttribute : System.Attribute
                {
                    public AAttribute(string s)
                    { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_neighbor_width_outside_attributed_declaration() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    [System.Obsolete] void M() { } int extraordinarilyLongFieldName;
                }
                """
            );

    [Test]
    public Task Fix_type_parameter_exterior_shortens_nameof_before_descendant_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓struct S<[A(nameof(System.String))] T> { }
                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }↑
                """,
                """
                struct S<
                    [A(nameof(System.String))]
                    T
                > { }
                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """
            );
}
