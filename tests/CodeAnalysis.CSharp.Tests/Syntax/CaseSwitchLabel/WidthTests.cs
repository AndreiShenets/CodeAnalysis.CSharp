using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CaseSwitchLabel;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(CaseSwitchLabelSyntax),
            typeof(SwitchSectionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 30
        )
    ]
    public Task No_diagnostic_for_overlong_label_where_moving_value_gains_no_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    void M(string value)
                    {
                        switch (value)
                        {
                            case "overlong value":
                                break;
                        }
                    }
                }
                """
            );
}
