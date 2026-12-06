using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.UsingDirectives;

/// <summary>
/// Runs a using-directive analyzer, and its fix when the fixed code differs, without formatter TestArea metadata.
/// Documentation mode defaults to <c>None</c>, as in a build without <c>GenerateDocumentationFile</c>.
/// </summary>
internal sealed class UsingDirectiveVerifier<TAnalyzer, TFix>
    where TAnalyzer : DiagnosticAnalyzer, new()
    where TFix : CodeFixProvider, new()
{
    private readonly CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> _test =
        new()
        {
            ReferenceAssemblies = TestReferenceAssemblies.Net110
        };

    internal DocumentationMode DocumentationMode { get; init; } = DocumentationMode.None;

    /// <summary>Other project files, analyzed but never changed by the fix.</summary>
    internal string[] OtherFiles { get; init; } = [];

    internal string? EditorConfig { get; init; }

    internal bool AllowCompilerErrors { get; init; }

    internal bool TreatWarningsAsErrors { get; init; }

    /// <summary>For fixtures whose own <c>#pragma warning restore</c> cancels the harness's suppression check.</summary>
    internal bool SkipSuppressionCheck { get; init; }

    internal Task VerifyNoDiagnosticAsync(string code) => VerifyFixAsync(code, code);

    internal async Task VerifyFixAsync(string code, string fixedCode)
    {
        ParsedDiagnosticMarkup markup = DiagnosticMarkupParser.Parse(code);

        _test.TestState
            .Sources
            .Add(markup.Source);

        _test.FixedState
            .Sources
            .Add(fixedCode);

        foreach (string otherFile in OtherFiles)
        {
            _test.TestState
                .Sources
                .Add(otherFile);

            _test.FixedState
                .Sources
                .Add(otherFile);
        }

        if (EditorConfig is not null)
        {
            _test.TestState
                .AnalyzerConfigFiles
                .Add(("/0/.editorconfig", EditorConfig));
        }

        if (AllowCompilerErrors)
        {
            _test.CompilerDiagnostics = CompilerDiagnostics.None;
        }

        DiagnosticDescriptor descriptor = new TAnalyzer().SupportedDiagnostics[0];

        foreach (ExpectedDiagnosticMarker marker in markup.Diagnostics)
        {
            _test.TestState
                .ExpectedDiagnostics
                .Add(new DiagnosticResult(descriptor).WithSpan(marker.LineSpan));
        }

        _test.SolutionTransforms
            .Add(
                (solution, projectId) =>
                    solution.WithProjectParseOptions(
                        projectId,
                        ((CSharpParseOptions)solution.GetProject(projectId)!.ParseOptions!)
                            .WithDocumentationMode(DocumentationMode)
                    )
            );

        if (SkipSuppressionCheck)
        {
            _test.TestBehaviors |= TestBehaviors.SkipSuppressionCheck;
        }

        if (TreatWarningsAsErrors)
        {
            _test.SolutionTransforms
                .Add(
                    (solution, projectId) =>
                        solution.WithProjectCompilationOptions(
                            projectId,
                            solution.GetProject(projectId)
                                !.CompilationOptions
                                !.WithGeneralDiagnosticOption(ReportDiagnostic.Error)
                        )
                );
        }

        await _test.RunAsync();
    }
}
