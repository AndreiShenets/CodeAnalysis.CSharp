using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

public static partial class DiagnosticTestExtensions
{
    extension<TAnalyzer>(CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> test)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        public CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> WithOutputKind(OutputKind outputKind)
        {
            test.TestState.OutputKind = outputKind;
            return test;
        }

        public CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> AsConsoleApplication()
            => test.WithOutputKind(OutputKind.ConsoleApplication);

        public CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> WithPreprocessorSymbols(params string[] symbols)
        {
            test.SolutionTransforms.Add(
                (solution, projectId) =>
                {
                    CSharpParseOptions parseOptions =
                        solution.GetProject(projectId)?.ParseOptions as CSharpParseOptions ?? CSharpParseOptions.Default;

                    return solution.WithProjectParseOptions(
                        projectId,
                        parseOptions.WithPreprocessorSymbols(symbols)
                    );
                }
            );

            return test;
        }
    }

    extension<TAnalyzer, TFix>(CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> test)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TFix : CodeFixProvider, new()
    {
        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> WithOutputKind(OutputKind outputKind)
        {
            test.TestState.OutputKind = outputKind;
            return test;
        }

        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> AsConsoleApplication()
            => test.WithOutputKind(OutputKind.ConsoleApplication);

        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> WithPreprocessorSymbols(params string[] symbols)
        {
            test.SolutionTransforms.Add(
                (solution, projectId) =>
                {
                    CSharpParseOptions parseOptions =
                        solution.GetProject(projectId)?.ParseOptions as CSharpParseOptions ?? CSharpParseOptions.Default;

                    return solution.WithProjectParseOptions(
                        projectId,
                        parseOptions.WithPreprocessorSymbols(symbols)
                    );
                }
            );

            return test;
        }
    }
}
