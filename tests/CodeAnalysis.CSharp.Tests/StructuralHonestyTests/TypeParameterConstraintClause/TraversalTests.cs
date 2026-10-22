using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterConstraintClause;

[Skip("All current test classes are temporarily skipped.")]
public class TraversalTests
{
    [Test]
    public Task Fix_nested_local_function_retains_independent_list_width_decision() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(44)
            .VerifyAsync(
                """
                ↓class C
                {
                    void Outer<T>() where T : class
                    {
                        void Local<TFirstParameterName, TSecondParameterName>() { }
                    }
                }↑
                """,
                """
                class C
                {
                    void Outer<T>() where T : class
                    {
                        void Local<
                            TFirstParameterName,
                            TSecondParameterName
                        >() { }
                    }
                }
                """
            );

    [Test]
    public Task Fix_type_parameter_attribute_descendants_remain_reachable() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M<[A(nameof(
                System.String))] T>() where T : class { }
                }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }↑
                """,
                """
                class C
                {
                    void M<
                        [
                            A(nameof(
                                System.String
                            ))
                        ]
                        T
                    >()
                        where T : class
                    { }
                }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """
            );

    [Test]
    public Task Fix_parameter_attribute_descendants_remain_reachable() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M<T>([A(nameof(
                System.String))] int value) where T : class { }
                }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }↑
                """,
                """
                class C
                {
                    void M<T>(
                        [
                            A(nameof(
                                System.String
                            ))
                        ]
                        int value
                    )
                        where T : class
                    { }
                }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_method_width_confined_to_adjacent_declaration() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    void M<T>() where T : class { } int exceptionallyLongAdjacentFieldName;
                }
                """
            );
}
