using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.CompilationUnit;

[Skip("All current test classes are temporarily skipped.")]
public class ScriptTests
{
    [Test]
    public Task Fix_script_fields_methods_properties_and_statements()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest().WithFixIterations();

        test.SolutionTransforms.Add(
            (solution, projectId) =>
            {
                foreach (DocumentId documentId in solution.GetProject(projectId)!.DocumentIds)
                {
                    solution = solution.WithDocumentSourceCodeKind(documentId, SourceCodeKind.Script);
                }

                return solution;
            }
        );

        return test.VerifyAsync(
            """
                ↓int value = 1; int P => value; void M() { } System.Console.WriteLine(P);
                event System.Action E; event System.Action F { add { } remove { } } class C { }↑
            """,
            """
            int value = 1;
            int P => value;
            void M() { }
            System.Console.WriteLine(P);
            event System.Action E;
            event System.Action F { add { } remove { } }
            class C { }
            """
        );
    }
}
