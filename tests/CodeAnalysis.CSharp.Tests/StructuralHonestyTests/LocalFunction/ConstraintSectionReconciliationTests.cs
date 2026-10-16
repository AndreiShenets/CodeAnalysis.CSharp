using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.LocalFunction;

public class ConstraintSectionReconciliationTests
{
    [Test]
    public Task Fix_first_parameter_descendant_break_normalizes_list_and_preserves_section_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .AsConsoleApplication()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓void Local<T>([A(nameof(System.String))] int value)
                    where T : class { }↑

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """,
                """
                void Local<T>(
                    [A(nameof(
                        System.String
                    ))] int value
                )
                    where T : class { }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """
            );

    [Test]
    public Task Fix_first_type_parameter_descendant_break_normalizes_list_and_preserves_section_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .AsConsoleApplication()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓void Local<[A(nameof(System.String))] T>()
                    where T : class { }↑

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """,
                """
                void Local<
                    [A(nameof(
                        System.String
                    ))] T
                >()
                    where T : class { }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """
            );

    [Test]
    public Task Fix_attribute_and_default_descendants_use_reconciled_parameter_baselines_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .AsConsoleApplication()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓void Local<T>([A(nameof(System.String))] int value, string text = nameof(System.Int32))
                    where T : class { }↑

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """,
                """
                void Local<T>(
                    [A(nameof(
                        System.String
                    ))] int value,
                    string text = nameof(
                        System.Int32
                    )
                )
                    where T : class { }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """
            );
}
