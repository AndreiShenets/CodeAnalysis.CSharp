using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.StructDeclaration;

public partial class WidthTests
{
    [Test]
    [TestArea(
        typeof(StructDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        MaxLineLength = 31
    )]
    public Task No_diagnostic_for_attribute_exterior_one_below_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(31)
            .VerifyAsync(
                """
                [System.Obsolete] struct S { }
                """
            );

    [Test]
    [TestArea(
        typeof(StructDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 30
    )]
    public Task No_diagnostic_for_attribute_exterior_at_exact_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                [System.Obsolete] struct S { }
                """
            );

    [Test]
    [TestArea(
        typeof(StructDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 29
    )]
    public Task Fix_exterior_at_limit_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                ↓[System.Obsolete] struct S { }↑
                """,
                """
                [System.Obsolete]
                struct S { }
                """
            );
}
