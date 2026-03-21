using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalysis.CSharp.Tests.Testing;

public static class DiagnosticTestExtensions
{
    // False positive IDE0051: The field is used in the string interpolation in the extension blocks
#pragma warning disable IDE0051
    private const string AdditionalFilePrefix = "/0/AdditionalFile";
#pragma warning restore IDE0051

    extension<TAnalyzer>(TAnalyzer)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        public static Task Verify(string code)
            => new CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>()
                .WithCode(code)
                .RunAsync();

        public static CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> Test()
            => new();

        public static CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> WithFix<TFix>()
            where TFix : CodeFixProvider, new()
            => new();
    }

    extension<TAnalyzer>(CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> test)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        public CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> WithCode(string code)
        {
            test.TestCode = code;
            return test;
        }

        public CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> WithOutputKind(OutputKind outputKind)
        {
            test.TestState.OutputKind = outputKind;
            return test;
        }

        public CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> AsConsoleApplication()
            => test.WithOutputKind(OutputKind.ConsoleApplication);

        public CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> AddAdditionalFile(string content)
        {
            test.TestState.AdditionalFiles.Add(($"{AdditionalFilePrefix}{test.TestState.AdditionalFiles.Count}.txt", content));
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
                test.AddAdditionalFile(content);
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

        public Task VerifyDiagnostic(string code)
            => test.WithCode(code).RunAsync();

        public Task VerifyDiagnostic(string code, DiagnosticResult expectedDiagnostic)
            => test.VerifyDiagnostic(code, [expectedDiagnostic]);

        public Task VerifyDiagnostic(string code, params DiagnosticResult[] expectedDiagnostics)
        {
            test.WithCode(code);
            test.ExpectedDiagnostics.AddRange(expectedDiagnostics);
            return test.RunAsync();
        }
    }

    extension<TAnalyzer, TFix>(CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> test)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TFix : CodeFixProvider, new()
    {
        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> WithCode(string code)
        {
            test.TestCode = code;
            return test;
        }

        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> WithFixedCode(string fixedCode)
        {
            test.FixedCode = fixedCode;
            return test;
        }

        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> WithOutputKind(OutputKind outputKind)
        {
            test.TestState.OutputKind = outputKind;
            test.FixedState.OutputKind = outputKind;
            return test;
        }

        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> AsConsoleApplication()
            => test.WithOutputKind(OutputKind.ConsoleApplication);

        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> AddAdditionalFile(string content)
        {
            test.TestState.AdditionalFiles.Add(($"{AdditionalFilePrefix}{test.TestState.AdditionalFiles.Count}.txt", content));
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
                test.AddAdditionalFile(content);
            }

            return test;
        }

        public CSharpCodeFixTest<TAnalyzer, TFix, DefaultVerifier> AddAdditionalFiles(params (string FileName, string Content)[] files)
        {
            foreach ((string fileName, string content) in files)
            {
                test.AddAdditionalFile(fileName, content);
            }

            return test;
        }

        public Task VerifyAsync(string code, string fixedCode)
            => test.VerifyDiagnosticAndFix(code, fixedCode);

        public Task VerifyAsync(string code, string fixedCode, DiagnosticResult expectedDiagnostic)
            => test.VerifyDiagnosticAndFix(code, fixedCode, [expectedDiagnostic]);

        public Task VerifyAsync(string code, string fixedCode, params DiagnosticResult[] expectedDiagnostics)
            => test.VerifyDiagnosticAndFix(code, fixedCode, expectedDiagnostics);

        public Task VerifyDiagnosticAndFix(string code, string fixedCode)
        {
            test.WithCode(code)
                .WithFixedCode(fixedCode);

            return test.RunAsync();
        }

        public Task VerifyDiagnosticAndFix(string code, string fixedCode, DiagnosticResult expectedDiagnostic)
            => test.VerifyDiagnosticAndFix(code, fixedCode, [expectedDiagnostic]);

        public Task VerifyDiagnosticAndFix(string code, string fixedCode, params DiagnosticResult[] expectedDiagnostics)
        {
            test.WithCode(code)
                .WithFixedCode(fixedCode);

            test.ExpectedDiagnostics.AddRange(expectedDiagnostics);
            return test.RunAsync();
        }
    }
}
