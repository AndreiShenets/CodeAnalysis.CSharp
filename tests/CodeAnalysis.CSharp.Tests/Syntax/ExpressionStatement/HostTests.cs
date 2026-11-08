using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ExpressionStatement;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(ExpressionStatementSyntax),
        typeof(GlobalStatementSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant
    )]
    public async Task No_diagnostic_for_final_script_expression_without_semicolon()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test = StructuralHonestyAnalyzer.CreateTest();

        test.SolutionTransforms.Add(
            (solution, projectId) =>
                solution
                    .WithDocumentSourceCodeKind(
                        solution.GetProject(projectId)!.DocumentIds.Single(),
                        SourceCodeKind.Script
                    )
                    .WithProjectParseOptions(projectId, new CSharpParseOptions(kind: SourceCodeKind.Script))
        );

        await test.VerifyAsync(
            """
            1 + 2
            """
        );
    }

    [Test]
    [TestArea(
        typeof(ExpressionStatementSyntax),
        typeof(GlobalStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_top_level_terminator_joins_at_root_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                ↓System.Console.WriteLine()
                        ;↑
                """,
                """
                System.Console.WriteLine();
                """
            );

    [Test]
    [TestArea(
        typeof(ExpressionStatementSyntax),
        typeof(IfStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_embedded_guarded_terminator_uses_body_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool run)
                {
                    if (run)
                        ↓System.Console.WriteLine() // keep
                                ;↑
                }
            }
            """,
            """
            class C
            {
                void M(bool run)
                {
                    if (run)
                        System.Console.WriteLine() // keep
                        ;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ExpressionStatementSyntax),
        typeof(SwitchSectionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_switch_section_guarded_terminator_uses_entry_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        default:
                            ↓System.Console.WriteLine() // keep
                                    ;↑

                            break;
                    }
                }
            }
            """,
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        default:
                            System.Console.WriteLine() // keep
                            ;

                            break;
                    }
                }
            }
            """
        );
}
