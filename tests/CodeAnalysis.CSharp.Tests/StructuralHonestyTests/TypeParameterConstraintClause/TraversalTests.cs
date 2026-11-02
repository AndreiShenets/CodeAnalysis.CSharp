using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterConstraintClause;

public class TraversalTests
{
    [Test]
    [Skip(
        "Local-function list-width composition belongs to #132/#265, not clause interiors: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/132"
    )]
    public Task Fix_nested_local_function_retains_independent_list_width_decision() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [Skip(
        "Type-parameter/attribute descendant composition belongs to #265: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/265"
    )]
    public Task Fix_type_parameter_attribute_descendants_remain_reachable() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [Skip(
        "Parameter/attribute descendant composition belongs to #264: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/264"
    )]
    public Task Fix_parameter_attribute_descendants_remain_reachable() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [Skip(
        "Adjacent-member layout and method measurement bounds require #273's contract review: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/273"
    )]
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
