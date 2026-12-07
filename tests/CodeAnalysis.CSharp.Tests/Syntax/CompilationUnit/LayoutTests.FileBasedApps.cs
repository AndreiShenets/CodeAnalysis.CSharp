using System.Collections.Generic;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CompilationUnit;

public partial class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(CompilationUnitSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.Directive
        )
    ]
    public Task Fix_all_file_based_app_root_child_groups_preserves_directive_header()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
                .CreateTest()
                .AsConsoleApplication();

        // Exercise compiler trivia preservation; SDK package/project/include resolution is outside this test.
        test.SolutionTransforms
            .Add(
                (solution, projectId) =>
                {
                    CSharpParseOptions parseOptions =
                        (CSharpParseOptions)solution.GetProject(projectId)!.ParseOptions!;

                    return solution.WithProjectParseOptions(
                        projectId,
                        parseOptions.WithFeatures(
                            [
                                new KeyValuePair<string, string>("FileBasedProgram", "true")
                            ]
                        )
                    );
                }
            );

        test.TestState
            .AdditionalReferences
            .Add(
                MetadataReference
                    .CreateFromFile(typeof(StructuralHonestyAnalyzer).Assembly.Location)
                    .WithAliases(["First", "Second"])
            );

        return test.VerifyAsync(
            """
            #:sdk Microsoft.NET.Sdk
            #:property  Nullable=enable

            #:package Example.Package@1.0.0
            #:project ./Example/Example.csproj
            #:include  ./Example.cs

                ↓extern alias First; extern alias Second; using FirstNamespace = First::AndreiShenets.CodeAnalysis.CSharp; using SecondNamespace = Second::AndreiShenets.CodeAnalysis.CSharp; [assembly: System.CLSCompliant(true)] [module: System.Security.UnverifiableCode] System.Console.WriteLine(1); System.Console.WriteLine(2);
            if (true)
            {
                System.Console.WriteLine(3);
            }
            System.Console.WriteLine(4); class A { } class B { }↑
            """,
            """
            #:sdk Microsoft.NET.Sdk
            #:property  Nullable=enable

            #:package Example.Package@1.0.0
            #:project ./Example/Example.csproj
            #:include  ./Example.cs

            extern alias First;
            extern alias Second;

            using FirstNamespace = First::AndreiShenets.CodeAnalysis.CSharp;
            using SecondNamespace = Second::AndreiShenets.CodeAnalysis.CSharp;

            [assembly: System.CLSCompliant(true)]
            [module: System.Security.UnverifiableCode]

            System.Console.WriteLine(1);
            System.Console.WriteLine(2);

            if (true)
            {
                System.Console.WriteLine(3);
            }

            System.Console.WriteLine(4);

            class A { }

            class B { }
            """
        );
    }
}
