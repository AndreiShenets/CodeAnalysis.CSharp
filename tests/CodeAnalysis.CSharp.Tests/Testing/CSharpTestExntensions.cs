using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

public abstract class T<TAnalyzer, TFix>
    where TAnalyzer : DiagnosticAnalyzer, new()
    where TFix : CodeFixProvider, new()
{
    private T()
    {
    }
}

// False positive IDE0051: The method is used inside extension blocks
#pragma warning disable IDE0051
public static partial class CSharpTestExtensions
{
    extension<TAnalyzer>(TAnalyzer)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        public static CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> CreateTest() => new();

        public static Task VerifyAsync(string code, CancellationToken cancellationToken = default)
        {
            (string source, IEnumerable<DiagnosticResult> expectedDiagnosticResults) = GetExpectedDiagnostics<TAnalyzer>(code);

            CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> test = CreateTest<TAnalyzer>();

            test.TestCode = source;
            test.ExpectedDiagnostics.AddRange(expectedDiagnosticResults);

            return test.RunAsync(cancellationToken);
        }

        private static (string Source, IEnumerable<DiagnosticResult> ExpectedDiagnostics) GetExpectedDiagnostics(string code)
        {
            ParsedDiagnosticMarkup markup = DiagnosticMarkupParser.Parse(code);

            TAnalyzer analyzer = new();
            ImmutableDictionary<string, DiagnosticDescriptor> supportedDiagnostics =
                analyzer.SupportedDiagnostics.ToImmutableDictionary(
                    static descriptor => descriptor.Id,
                    StringComparer.Ordinal
                );

            IEnumerable<DiagnosticResult> expectedDiagnosticResults =
                markup.Diagnostics.Select(
                    d =>
                    {
                        DiagnosticDescriptor descriptor =
                            d.DiagnosticId switch
                            {
                                null => analyzer.SupportedDiagnostics.First(),
                                _ => supportedDiagnostics[d.DiagnosticId]
                            };

                        return new DiagnosticResult(descriptor).WithSpan(d.LineSpan);
                    }
                );

            return (markup.Source, expectedDiagnosticResults);
        }
    }

    extension<TAnalyzer, TFix>(T<TAnalyzer, TFix>)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TFix : CodeFixProvider, new()
    {
        public static CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> CreateTest() => new();

        public static Task VerifyAsync(string code, string fixedCode, CancellationToken cancellationToken = default) =>
            new CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier>()
                .VerifyAsync(code, fixedCode, cancellationToken);
    }

    extension<TAnalyzer>(CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> test)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        public Task VerifyAsync(string code, CancellationToken cancellationToken = default)
        {
            (string source, IEnumerable<DiagnosticResult> expectedDiagnosticResults) = GetExpectedDiagnostics<TAnalyzer>(code);

            test.TestCode = source;
            test.ExpectedDiagnostics.AddRange(expectedDiagnosticResults);

            return test.RunAsync(cancellationToken);
        }
    }

    extension<TAnalyzer, TFix>(CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> test)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TFix : CodeFixProvider, new()
    {
        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> WithFixIterations(int incrementalIterations = 1)
        {
            test.NumberOfIncrementalIterations = incrementalIterations;
            test.NumberOfFixAllIterations = 1;
            return test;
        }

        public Task VerifyAsync(string code, string fixedCode, CancellationToken cancellationToken = default)
        {
            (string source, IEnumerable<DiagnosticResult> expectedDiagnosticResults) = GetExpectedDiagnostics<TAnalyzer>(code);

            test.TestCode = source;
            test.FixedCode = fixedCode;
            test.ExpectedDiagnostics.AddRange(expectedDiagnosticResults);

            return test.RunAsync(cancellationToken);
        }
    }
}
#pragma warning restore IDE0051
