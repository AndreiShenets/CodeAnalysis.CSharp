using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

internal static class FormatterVerification
{
    internal static async Task PrepareAsync(
        AnalyzerTest<DefaultVerifier> test,
        AssertionKind assertion,
        CancellationToken cancellationToken
    )
    {
        if (test is IFormatterVerification verification)
        {
            verification.Assertion = assertion;
            return;
        }

        // Plain Roslyn builders have no overridable async hook here. Read their configured
        // project asynchronously before verification, using the same project-construction path.
        FormattingOptions options = await FormatterTestConfiguration.ReadAsync(test, cancellationToken);

        FormatterTestMetadata.ValidateCurrentCase(options, assertion);
    }

    internal static async Task ValidateAsync(
        Project project,
        AssertionKind assertion,
        CancellationToken cancellationToken
    )
    {
        FormattingOptions options = await FormatterTestConfiguration.ReadAsync(project, cancellationToken);

        FormatterTestMetadata.ValidateCurrentCase(options, assertion);
    }

    internal static SolutionState Evaluate<TAnalyzer>(AnalyzerTest<DefaultVerifier> test)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        TAnalyzer analyzer = new();

        return test.TestState
            .WithInheritedValuesApplied(null, [])
            .WithProcessedMarkup(
                test.MarkupOptions,
                analyzer.SupportedDiagnostics.Length == 1
                    ? analyzer.SupportedDiagnostics[0]
                    : null,
                analyzer.SupportedDiagnostics,
                [],
                "/0/Test0.cs"
            );
    }

    internal static AssertionKind GetAssertion(SolutionState state) =>
        state.ExpectedDiagnostics.Count == 0
            ? AssertionKind.NoDiagnostic
            : AssertionKind.Diagnostic;
}

internal interface IFormatterVerification
{
    AssertionKind? Assertion { get; set; }
}

internal sealed class FormatterAnalyzerTest<TAnalyzer>
    : CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>,
        IFormatterVerification
    where TAnalyzer : DiagnosticAnalyzer, new()
{
    public AssertionKind? Assertion { get; set; }

    protected override async
        Task<
            (
                Compilation compilation,
                ImmutableArray<Diagnostic> generatorDiagnostics
            )
        >
        GetProjectCompilationAsync(
            Project project,
            IVerifier verifier,
            CancellationToken cancellationToken
        )
    {
        AssertionKind assertion =
            Assertion
            ?? FormatterVerification.GetAssertion(FormatterVerification.Evaluate<TAnalyzer>(this));

        await FormatterVerification.ValidateAsync(project, assertion, cancellationToken);

        return await base.GetProjectCompilationAsync(project, verifier, cancellationToken);
    }
}

internal sealed class FormatterCodeFixTest<TAnalyzer, TFix>
    : CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier>,
        IFormatterVerification
    where TAnalyzer : DiagnosticAnalyzer, new()
    where TFix : CodeFixProvider, new()
{
    public FormatterCodeFixTest()
    {
        NumberOfIncrementalIterations = 1;
        NumberOfFixAllIterations = 1;
    }

    public AssertionKind? Assertion { get; set; }

    protected override async
        Task<
            (
                Compilation compilation,
                ImmutableArray<Diagnostic> generatorDiagnostics
            )
        >
        GetProjectCompilationAsync(
            Project project,
            IVerifier verifier,
            CancellationToken cancellationToken
        )
    {
        SolutionState initial = FormatterVerification.Evaluate<TAnalyzer>(this);

        bool changesSource =
            FixedState.Sources.Count > 0
            && !initial.Sources
                .Select(source => (source.filename, source.content.ToString()))
                .SequenceEqual(
                    FixedState.Sources
                        .Select(
                            source => (source.filename, source.content.ToString())
                        )
                );

        AssertionKind assertion =
            Assertion
            ?? (
                changesSource
                    ? AssertionKind.Fix
                    : FormatterVerification.GetAssertion(initial)
            );

        await FormatterVerification.ValidateAsync(project, assertion, cancellationToken);

        return await base.GetProjectCompilationAsync(project, verifier, cancellationToken);
    }
}
