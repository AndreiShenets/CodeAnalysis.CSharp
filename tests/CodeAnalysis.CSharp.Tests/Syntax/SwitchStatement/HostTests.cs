using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SwitchStatement;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
            typeof(GlobalStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_top_level_switch_uses_root_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                ↓switch (args.Length) {
                        case 0:
                        break;

                        default:
                        break; }↑
                """,
                """
                switch (args.Length)
                {
                    case 0:
                        break;

                    default:
                        break;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
            typeof(SwitchSectionSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_nested_switch_uses_its_section_statement_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        default:
                            ↓switch (value) { case 1:
                                    break; }↑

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
                            switch (value)
                            {
                                case 1:
                                    break;
                            }

                            break;
                    }
                }
            }
            """
        );
}
