using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalysis.CSharp.Tests.Testing;

public static class DiagnosticTestExtensions
{
    extension<T>(T)
        where T : DiagnosticAnalyzer, new()
    {
        public static Task VerifyNoDiagnosticAsync(string code)
            => CSharpAnalyzerVerifier<T, DefaultVerifier>.VerifyAnalyzerAsync(code);

        public static CSharpCodeFixTest<T, TFix, DefaultVerifier> WithFix<TFix>() where TFix : CodeFixProvider, new()
            => new CSharpCodeFixTest<T, TFix, DefaultVerifier>();
    }

    extension<T, TFix>(CSharpCodeFixTest<T, TFix, DefaultVerifier> test)
        where T : DiagnosticAnalyzer, new()
        where TFix : CodeFixProvider, new()
    {
        public async Task VerifyAsync(string code, string fixedCode)
        {
            test.ExpectedDiagnostics.Add();
            test.TestCode = code;
            test.FixedCode = fixedCode;
            test.TestState.AdditionalFiles.Add();

            await test.RunAsync();
        }
    }
}
