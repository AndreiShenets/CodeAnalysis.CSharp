using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.AttributeList;

public partial class TriviaTests
{
    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task Fix_explicit_lf_changes_only_owned_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓[assembly: System.Reflection.AssemblyTitle(\r\n  \"title\")\r]↑",
                "[assembly:\n    System.Reflection.AssemblyTitle(\r\n  \"title\")\n]"
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        InputEndOfLine = InputLineEnding.CrLf,
        Trivia = TriviaKind.Directive
    )]
    public Task Fix_directive_terminating_endings_remain_exact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓[assembly:\r\n\r\n  #region Attributes  \r\n\r\nSystem.CLSCompliant(true)\r\n\r\n  #endregion  \r\n\r\n]↑",
                "[assembly:\n  #region Attributes  \r\n    System.CLSCompliant(true)\n  #endregion  \r\n]"
            );
}
