using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SharedRules.LineEndings;

public class Tests
{
    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        InputEndOfLine = InputLineEnding.Lf,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_infers_lf_for_introduced_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "// first\n↓interface I { } interface J { }↑",
                "// first\ninterface I { }\ninterface J { }"
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        InputEndOfLine = InputLineEnding.CrLf,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_infers_crlf_for_introduced_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "// first\r\n↓interface I { } interface J { }↑",
                "// first\r\ninterface I { }\r\ninterface J { }"
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        InputEndOfLine = InputLineEnding.Cr,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_infers_cr_for_introduced_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "// first\r↓interface I { } interface J { }↑",
                "// first\rinterface I { }\rinterface J { }"
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        InputEndOfLine = InputLineEnding.Mixed,
        Settings = SettingsInput.InvalidEndOfLine,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_invalid_eol_setting_infers_first_ending_and_preserves_existing_breaks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("invalid")
            .VerifyAsync(
                "// first\r\n↓interface I { } interface J { }\ninterface K { }\rinterface L { }↑",
                "// first\r\ninterface I { }\r\ninterface J { }\ninterface K { }\rinterface L { }"
            );
}
