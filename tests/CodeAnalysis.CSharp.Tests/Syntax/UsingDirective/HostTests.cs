using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.UsingDirective;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(UsingDirectiveSyntax),
            typeof(NamespaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_nested_namespace_placement_precedes_header_and_alias_target_continuations() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            namespace Outer
            {
                ↓namespace Inner { using
            System.Collections; using
            Text =
            System.String
            // terminator
                              ; }↑
            }
            """,
            """
            namespace Outer
            {
                namespace Inner
                {
                    using
                        System.Collections;
                    using
                        Text =
                            System.String
                    // terminator
                    ;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(UsingDirectiveSyntax),
            typeof(FileScopedNamespaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_file_scoped_namespace_unsafe_alias_uses_unindented_directive_baseline()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        test.SolutionTransforms
            .Add(
                (solution, projectId) =>
                    solution.WithProjectCompilationOptions(
                        projectId,
                        (
                            (CSharpCompilationOptions)solution.GetProject(projectId)!.CompilationOptions!
                        ).WithAllowUnsafe(true)
                    )
            );

        return test.VerifyAsync(
            """
            namespace Example;

            ↓using unsafe
                        Pointer =
                            int*

                        ;↑
            """,
            """
            namespace Example;

            using unsafe
                Pointer =
                    int*;
            """
        );
    }
}
