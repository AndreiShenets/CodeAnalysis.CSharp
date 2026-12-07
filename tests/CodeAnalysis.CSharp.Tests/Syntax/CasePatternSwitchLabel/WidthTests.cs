using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CasePatternSwitchLabel;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(CasePatternSwitchLabelSyntax),
            typeof(SwitchSectionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            Items = ItemCount.Single,
            MaxLineLength = 44
        )
    ]
    public Task No_diagnostic_for_label_with_when_clause_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(44)
            .VerifyAsync(
                """
                class C
                {
                    void M(int value)
                    {
                        switch (value)
                        {
                            case int x when x > 9 && x < 99:
                                break;
                        }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(CasePatternSwitchLabelSyntax),
            typeof(SwitchSectionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 43
        )
    ]
    public Task Fix_label_one_above_limit_moves_when_clause_to_label_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(43)
            .VerifyAsync(
                """
                class C
                {
                    void M(int value)
                    {
                        switch (value)
                        {
                            ↓case int x when x > 9 && x < 99:↑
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
                            case int x
                            when x > 9 && x < 99:
                                break;
                        }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(CasePatternSwitchLabelSyntax),
            typeof(SwitchSectionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 30
        )
    ]
    public Task No_diagnostic_for_unavoidable_width_without_when_clause_or_after_it_is_separated() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    void M(int value, bool b)
                    {
                        switch (value)
                        {
                            case int x
                            when !!!!!!!!!!!!!!b:
                                break;

                            case > 1000000000:
                                break;
                        }
                    }
                }
                """
            );
}
