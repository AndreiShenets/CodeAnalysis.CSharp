using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Argument;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(ArgumentSyntax),
        typeof(TupleExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_tuple_element_name_break_uses_argument_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                (int first, int second) M() =>
                    (
                        first: 1,
                        ↓second:
                    2↑
                    );
            }
            """,
            """
            class C
            {
                (int first, int second) M() =>
                    (
                        first: 1,
                        second:
                            2
                    );
            }
            """
        );
}
