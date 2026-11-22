using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.LabeledStatement;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(LabeledStatementSyntax),
        typeof(SwitchSectionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_switch_section_label_uses_one_level_left_of_section_statements() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int n)
                {
                    switch (n)
                    {
                        ↓case 1:
                            again:
                            n++;

                            if (n < 3)
                                goto again;

                            break;↑
                    }
                }
            }
            """,
            """
            class C
            {
                void M(int n)
                {
                    switch (n)
                    {
                        case 1:
                        again:
                            n++;

                            if (n < 3)
                                goto again;

                            break;
                    }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(LabeledStatementSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_top_level_label_stays_at_column_zero_and_separated_statement_keeps_statement_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                ↓int n = 0;

                    start:
                    n++;

                if (n < 3)
                    goto start;↑
                """,
                """
                int n = 0;

                start:
                n++;

                if (n < 3)
                    goto start;
                """
            );
}
