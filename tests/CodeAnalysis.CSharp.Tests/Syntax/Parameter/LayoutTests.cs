using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Parameter;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(ParameterSyntax),
        typeof(BracketedParameterListSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    [Skip(
        "Re-enable when parameter attribute placement reports original-tree diagnostics instead of AD0001: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/32"
    )]
    public Task Fix_indexer_parameter_without_bracketed_list_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    int this[↓[System.Runtime.InteropServices.In]
                int i↑] => i;
                }
                """,
                """
                class C
                {
                    int this[[System.Runtime.InteropServices.In]
                    int i] => i;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterSyntax),
        typeof(ParameterListSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Literal
    )]
    [Skip(
        "Re-enable when parameter attribute placement with a multiline default reports original-tree diagnostics without AD0001: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/32"
    )]
    public Task Fix_multiline_default_literal_separates_attribute_at_established_entry_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M(
                        ↓[System.Runtime.InteropServices.In] string value = @"first
                  last"↑
                    )
                    { }
                }
                """,
                """
                class C
                {
                    void M(
                        [System.Runtime.InteropServices.In]
                        string value = @"first
                  last"
                    )
                    { }
                }
                """
            );
}
