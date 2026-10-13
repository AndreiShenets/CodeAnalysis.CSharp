using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ParameterList;

public class CompositionTests
{
    [Test]
    public Task Fix_primary_constructor_list_becoming_multiline_after_descendant_formatting() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓struct S(string value = nameof(System.String)) { public string Value = value; }↑
                """,
                """
                struct S(
                    string value = nameof(
                        System.String
                    )
                ) { public string Value = value; }
                """
            );

    [Test]
    public Task Fix_container_prefix_remeasured_after_primary_parameter_replacement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                class LongContainer { ↓struct S<T>(int value) { public int Value = value; }↑ }
                """,
                """
                class LongContainer { struct S<
                    T
                >(
                    int value
                ) { public int Value = value; } }
                """
            );
}
