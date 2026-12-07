using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.NameEquals;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(NameEqualsSyntax),
            typeof(UsingDirectiveSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 32
        )
    ]
    public Task No_diagnostic_for_overlong_name_equals_even_when_moving_equals_would_make_the_name_line_fit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                using AliasNameThatIsLongEnoughX =
                    System.String;
                """
            );

    [Test]
    [
        TestArea(
            typeof(NameEqualsSyntax),
            typeof(UsingDirectiveSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 32
        )
    ]
    public Task Fix_lone_equals_joins_even_when_the_joined_header_exceeds_maximum_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                using ↓AliasNameThatIsLongEnoughX
                    =↑
                    System.String;
                """,
                """
                using AliasNameThatIsLongEnoughX =
                    System.String;
                """
            );
}
