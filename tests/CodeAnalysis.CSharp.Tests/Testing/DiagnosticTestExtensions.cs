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

namespace CodeAnalysis.CSharp.Tests.Testing;

// False positive IDE0051: The field is used in the string interpolation in the extension blocks
#pragma warning disable IDE0051
public static class DiagnosticTestExtensions
{
    private const string AdditionalFilePrefix = "/0/AdditionalFile";

    extension<TAnalyzer>(TAnalyzer)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        public static Task VerifyAsync(string code, CancellationToken cancellationToken = default)
        {
            (string source, IEnumerable<DiagnosticResult> expectedDiagnosticResults) = GetExpectedDiagnostics<TAnalyzer>(code);

            CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> test = new();

            test.TestCode = source;
            test.ExpectedDiagnostics.AddRange(expectedDiagnosticResults);

            return test.RunAsync(cancellationToken);
        }

        public static CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> WithFix<TFix>()
            where TFix : CodeFixProvider, new()
            => new();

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

        public CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> WithAdditionalFile(string content)
        {
            test.AddAdditionalFile($"{AdditionalFilePrefix}{test.TestState.AdditionalFiles.Count}.txt", content);
            return test;
        }

        public CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> AddAdditionalFile(string fileName, string content)
        {
            test.TestState.AdditionalFiles.Add((fileName, content));
            return test;
        }

        public CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> AddAdditionalFiles(params string[] contents)
        {
            foreach (string content in contents)
            {
                test.WithAdditionalFile(content);
            }

            return test;
        }

        public CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> AddAdditionalFiles(params (string FileName, string Content)[] files)
        {
            foreach ((string fileName, string content) in files)
            {
                test.AddAdditionalFile(fileName, content);
            }

            return test;
        }
    }

    extension<TAnalyzer, TFix>(CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> test)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TFix : CodeFixProvider, new()
    {
        public Task VerifyAsync(string code, string fixedCode, CancellationToken cancellationToken = default)
        {
            (string source, IEnumerable<DiagnosticResult> expectedDiagnosticResults) = GetExpectedDiagnostics<TAnalyzer>(code);

            test.TestCode = source;
            test.FixedCode = fixedCode;
            test.ExpectedDiagnostics.AddRange(expectedDiagnosticResults);

            return test.RunAsync(cancellationToken);
        }


        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> WithOutputKind(OutputKind outputKind)
        {
            test.TestState.OutputKind = outputKind;
            return test;
        }

        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> AsConsoleApplication()
            => test.WithOutputKind(OutputKind.ConsoleApplication);

        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> WithAdditionalFile(string content)
        {
            test.AddAdditionalFile($"{AdditionalFilePrefix}{test.TestState.AdditionalFiles.Count}.txt", content);
            return test;
        }

        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> AddAdditionalFile(string fileName, string content)
        {
            test.TestState.AdditionalFiles.Add((fileName, content));
            return test;
        }

        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> AddAdditionalFiles(params string[] contents)
        {
            foreach (string content in contents)
            {
                test.WithAdditionalFile(content);
            }

            return test;
        }

        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> AddAdditionalFiles(
            params (string FileName, string Content)[] files
        )
        {
            foreach ((string fileName, string content) in files)
            {
                test.AddAdditionalFile(fileName, content);
            }

            return test;
        }
    }
}
#pragma warning restore IDE0051
