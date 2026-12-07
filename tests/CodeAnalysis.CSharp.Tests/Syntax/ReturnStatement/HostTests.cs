using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ReturnStatement;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(ReturnStatementSyntax),
            typeof(IfStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_embedded_statement_parts_use_embedded_statement_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M(bool a)
                {
                    if (a)
                        ↓return
                    1 // keep
                    ;↑

                    return 2;
                }
            }
            """,
            """
            class C
            {
                int M(bool a)
                {
                    if (a)
                        return
                            1 // keep
                        ;

                    return 2;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ReturnStatementSyntax),
            typeof(SwitchSectionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_guarded_terminator_in_switch_section_uses_section_statement_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M(int x)
                {
                    switch (x)
                    {
                        case 1:
                            ↓return 1 // keep
                                    ;↑

                        default:
                            return 0;
                    }
                }
            }
            """,
            """
            class C
            {
                int M(int x)
                {
                    switch (x)
                    {
                        case 1:
                            return 1 // keep
                            ;

                        default:
                            return 0;
                    }
                }
            }
            """
        );
}
