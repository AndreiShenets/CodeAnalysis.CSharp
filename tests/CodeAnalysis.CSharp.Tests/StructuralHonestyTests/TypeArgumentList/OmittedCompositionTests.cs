using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeArgumentList;

public class OmittedCompositionTests
{
    [Test]
    public Task Fix_csharp14_nameof_joins_and_collapses_omitted_list()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
                .WithMaxLineLength(20)
                .WithFixIterations();

        test.SolutionTransforms.Add(
            (solution, projectId) => solution.WithProjectParseOptions(
                projectId,
                ((CSharpParseOptions)solution.GetProject(projectId)!.ParseOptions!).WithLanguageVersion(LanguageVersion.CSharp14)
            )
        );

        return test.VerifyAsync(
            """
            ↓class G<T> { }
            class C
            {
                string value = nameof(G
                    <
                >);
            }↑
            """,
            """
            class G<T> { }
            class C
            {
                string value = nameof(
                    G<>
                );
            }
            """
        );
    }

    [Test]
    public Task Fix_nested_unbound_type_preserves_each_arity() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class G<T, U> { public class H<V> { } }
                class C
                {
                    System.Type value = typeof(G<
                ,
                >.H<
                >);
                }↑
                """,
                """
                class G<T, U> { public class H<V> { } }
                class C
                {
                    System.Type value = typeof(G<,>.H<>);
                }
                """
            );

    [Test]
    public Task Fix_name_attachment_does_not_collapse_protected_omitted_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Type value = typeof(System.Tuple
                        <, // slot
                ,>);
                }↑
                """,
                """
                class C
                {
                    System.Type value = typeof(System.Tuple<
                        , // slot
                        ,
                    >);
                }
                """
            );
}
