using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

internal static class FormatterVerification
{
    internal static void Prepare(AnalyzerTest<DefaultVerifier> test, AssertionKind assertion)
    {
        if (test is IFormatterVerification verification)
        {
            verification.Assertion = assertion;
            return;
        }

        // Existing callers can also supply a plain Roslyn builder to VerifyAsync.
        test.SolutionTransforms.Add(
            (solution, projectId) =>
            {
                Validate(solution.GetProject(projectId)!, assertion);
                return solution;
            }
        );
    }

    internal static void Validate(Project project, AssertionKind assertion)
    {
        FormattingOptions options = FormatterTestConfiguration.Read(project);
        FormatterTestMetadata.ValidateCurrentCase(options, assertion);
    }

    internal static SolutionState Evaluate<TAnalyzer>(AnalyzerTest<DefaultVerifier> test)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        TAnalyzer analyzer = new();

        return test.TestState.WithInheritedValuesApplied(null, [])
            .WithProcessedMarkup(
                test.MarkupOptions,
                analyzer.SupportedDiagnostics.Length == 1 ? analyzer.SupportedDiagnostics[0] : null,
                analyzer.SupportedDiagnostics,
                [],
                "/0/Test0.cs"
            );
    }

    internal static AssertionKind GetAssertion(SolutionState state) =>
        state.ExpectedDiagnostics.Count == 0 ? AssertionKind.NoDiagnostic : AssertionKind.Diagnostic;
}

internal interface IFormatterVerification
{
    AssertionKind? Assertion { get; set; }
}

internal sealed class FormatterAnalyzerTest<TAnalyzer> : CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>, IFormatterVerification
    where TAnalyzer : DiagnosticAnalyzer, new()
{
    public AssertionKind? Assertion { get; set; }

    protected override AnalyzerOptions GetAnalyzerOptions(Project project)
    {
        AssertionKind assertion =
            Assertion ?? FormatterVerification.GetAssertion(FormatterVerification.Evaluate<TAnalyzer>(this));

        FormatterVerification.Validate(project, assertion);
        return base.GetAnalyzerOptions(project);
    }
}

internal sealed class FormatterCodeFixTest<TAnalyzer, TFix>
    : CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier>, IFormatterVerification
    where TAnalyzer : DiagnosticAnalyzer, new()
    where TFix : CodeFixProvider, new()
{
    public AssertionKind? Assertion { get; set; }

    protected override AnalyzerOptions GetAnalyzerOptions(Project project)
    {
        SolutionState initial = FormatterVerification.Evaluate<TAnalyzer>(this);

        bool changesSource =
            FixedState.Sources.Count > 0
            && !initial.Sources.Select(source => (source.filename, source.content.ToString()))
                .SequenceEqual(FixedState.Sources.Select(source => (source.filename, source.content.ToString())));

        AssertionKind assertion =
            Assertion
            ?? (changesSource
                ? AssertionKind.Fix
                : FormatterVerification.GetAssertion(initial));

        FormatterVerification.Validate(project, assertion);
        return base.GetAnalyzerOptions(project);
    }
}
