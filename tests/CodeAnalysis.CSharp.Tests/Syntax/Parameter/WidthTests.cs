using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Parameter;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(ParameterSyntax),
        typeof(BracketedParameterListSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 20,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable when indexer-parameter attribute width reports original-tree diagnostics instead of AD0001: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/32"
    )]
    public Task Fix_indexer_parameter_retains_current_prefix_after_exterior_correction() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                using System.Runtime.InteropServices;

                class C
                {
                    int this[↓[In, Out]
                int i↑] => i;
                }
                """,
                """
                using System.Runtime.InteropServices;

                class C
                {
                    int this[[
                        In,
                        Out
                    ]
                    int i] => i;
                }
                """
            );
}
