using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AttributeArgument;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(AttributeArgumentSyntax),
            typeof(AttributeArgumentListSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 40
        )
    ]
    public Task Fix_joinable_name_colon_break_keeps_other_arguments_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓[System.Obsolete(message
                    : "x", DiagnosticId = "A")]↑
                class C
                {
                }
                """,
                """
                [
                    System.Obsolete(
                        message: "x",
                        DiagnosticId = "A"
                    )
                ]
                class C
                {
                }
                """
            );
}
