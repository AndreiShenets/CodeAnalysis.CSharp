using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AttributeArgumentList;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(AttributeArgumentListSyntax),
            typeof(AttributeSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 40,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_line_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    [
                        System.Obsolete("abcdefg", true)
                    ]
                    void M() { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeArgumentListSyntax),
            typeof(AttributeSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_line_one_above_limit_chops_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    [
                        System.Obsolete↓("abcdefgh", true)↑
                    ]
                    void M() { }
                }
                """,
                """
                class C
                {
                    [
                        System.Obsolete(
                            "abcdefgh",
                            true
                        )
                    ]
                    void M() { }
                }
                """
            );
}
