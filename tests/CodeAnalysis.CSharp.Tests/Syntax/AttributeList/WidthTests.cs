using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AttributeList;

public partial class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_overlong_list_expands_while_short_root_list_stays_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓[assembly: System.CLSCompliant(false)][assembly: System.Reflection.AssemblyTitle(""), System.Reflection.AssemblyDescription("")]↑
                """,
                """
                [assembly: System.CLSCompliant(false)]
                [assembly:
                    System.Reflection.AssemblyTitle(""),
                    System.Reflection.AssemblyDescription(
                        ""
                    )
                ]
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 32,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_both_overlong_root_lists_expand() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                ↓[assembly: System.CLSCompliant(false), System.Reflection.AssemblyTitle("")]↑
                ↓[assembly: System.Reflection.AssemblyDescription(""), System.Reflection.AssemblyCompany("S")]↑
                """,
                """
                [assembly:
                    System.CLSCompliant(false),
                    System.Reflection.AssemblyTitle(
                        ""
                    )
                ]
                [assembly:
                    System.Reflection.AssemblyDescription(
                        ""
                    ),
                    System.Reflection.AssemblyCompany(
                        "S"
                    )
                ]
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 30,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task No_diagnostic_for_exhausted_opaque_argument_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                [assembly:
                    System.Reflection.AssemblyTitle(
                        "This delegated attribute argument remains unavoidably long."
                    )
                ]
                """
            );
}
