using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

// Compile isolated discovery inputs without registering their deliberately invalid tests with TUnit.
internal static class MetadataFixture
{
    internal static Assembly Compile(string source)
    {
        string[] referencePaths =
            ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator)
                .Concat(
                    [
                        typeof(TestAttribute).Assembly.Location,
                        typeof(TestAreaAttribute).Assembly.Location,
                        typeof(CSharpSyntaxNode).Assembly.Location,
                        typeof(SyntaxNode).Assembly.Location
                    ]
                )
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

        CSharpCompilation compilation =
            CSharpCompilation.Create(
                "MetadataProbe_" + Guid.NewGuid().ToString("N"),
                [CSharpSyntaxTree.ParseText(source)],
                referencePaths.Select(path => MetadataReference.CreateFromFile(path)),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
            );

        using MemoryStream image = new();

        EmitResult result = compilation.Emit(image);

        if (!result.Success)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, result.Diagnostics));
        }

        return System.Reflection.Assembly.Load(image.ToArray());
    }
}
