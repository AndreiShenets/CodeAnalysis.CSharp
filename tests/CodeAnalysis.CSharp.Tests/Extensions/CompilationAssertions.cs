using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

internal static class CompilationAssertions
{
    // Use the same runtime-reference source as the existing MetadataFixture compilation helper.
    private static readonly MetadataReference[] References =
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path))
            .ToArray();

    internal static async Task VerifyAsync(string source, OutputKind outputKind = OutputKind.DynamicallyLinkedLibrary)
    {
        CSharpCompilation compilation =
            CSharpCompilation.Create(
                "FormatterFixture",
                [CSharpSyntaxTree.ParseText(source)],
                References,
                new CSharpCompilationOptions(outputKind)
            );

        Diagnostic[] errors =
            compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToArray();

        await Assert.That(string.Join(Environment.NewLine, errors.Select(error => error.ToString()))).IsEqualTo(string.Empty);
    }
}
