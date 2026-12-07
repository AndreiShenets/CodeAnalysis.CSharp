using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ExpressionStatement;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(ExpressionStatementSyntax),
            typeof(GlobalStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_top_level_terminator_joins_at_root_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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
    [
        TestArea(
            typeof(ExpressionStatementSyntax),
            typeof(IfStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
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
    [
        TestArea(
            typeof(ExpressionStatementSyntax),
            typeof(SwitchSectionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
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
