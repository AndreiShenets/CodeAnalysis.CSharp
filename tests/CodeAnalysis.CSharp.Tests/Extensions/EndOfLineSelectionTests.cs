using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public class EndOfLineSelectionTests
{
    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task CreateEndOfLineTrivia_selects_configured_lf() =>
        VerifyAsync("class C\r\n{\n}\r", new FormattingOptions(120, IndentStyle.Space, 4, "lf"), "\n");

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.CrLf,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task CreateEndOfLineTrivia_selects_configured_crlf() =>
        VerifyAsync("class C\r\n{\n}\r", new FormattingOptions(120, IndentStyle.Space, 4, "crlf"), "\r\n");

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Cr,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task CreateEndOfLineTrivia_selects_configured_cr() =>
        VerifyAsync("class C\r\n{\n}\r", new FormattingOptions(120, IndentStyle.Space, 4, "cr"), "\r");

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        InputEndOfLine = InputLineEnding.Lf
    )]
    public Task CreateEndOfLineTrivia_infers_lf() =>
        VerifyAsync("class C\n{\n}\n", new FormattingOptions(120, IndentStyle.Space, 4, null), "\n");

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        InputEndOfLine = InputLineEnding.CrLf
    )]
    public Task CreateEndOfLineTrivia_infers_crlf() =>
        VerifyAsync("class C\r\n{\r\n}\r\n", new FormattingOptions(120, IndentStyle.Space, 4, null), "\r\n");

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        InputEndOfLine = InputLineEnding.Cr
    )]
    public Task CreateEndOfLineTrivia_infers_cr() =>
        VerifyAsync("class C\r{\r}\r", new FormattingOptions(120, IndentStyle.Space, 4, null), "\r");

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        InputEndOfLine = InputLineEnding.None
    )]
    public Task CreateEndOfLineTrivia_falls_back_to_lf_without_source_endings() =>
        VerifyAsync("class C { }", new FormattingOptions(120, IndentStyle.Space, 4, null), "\n");

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        InputEndOfLine = InputLineEnding.Mixed,
        Settings = SettingsInput.InvalidEndOfLine
    )]
    public async Task CreateEndOfLineTrivia_uses_first_source_ending_after_invalid_setting_binding()
    {
        const string source = "class C\r\n{\n}\r";

        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest().WithEndOfLine("invalid");

        test.TestCode = source;

        FormattingOptions options = await FormatterTestMetadata.GetEffectiveOptionsAsync(test);

        await Assert.That(options.LineEnding).IsNull();
        await VerifyAsync(source, options, "\r\n");
    }

    private static async Task VerifyAsync(string source, FormattingOptions options, string expected)
    {
        await CompilationAssertions.VerifyAsync(source);
        FormatterTestMetadata.ValidateCurrentCase(options, AssertionKind.DirectOperation);
        CompilationUnitSyntax root = CSharpSyntaxTree.ParseText(source).GetCompilationUnitRoot();

        SyntaxTrivia result = options.CreateEndOfLineTrivia(root, CancellationToken.None);

        await Assert.That(result.IsKind(SyntaxKind.EndOfLineTrivia)).IsTrue();
        await Assert.That(result.ToFullString()).IsEqualTo(expected);
        await Assert.That(root.ToFullString()).IsEqualTo(source);
    }
}
