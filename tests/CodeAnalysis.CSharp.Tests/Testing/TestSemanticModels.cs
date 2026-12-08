using System;
using System.Collections.Immutable;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

/// <summary>Binds parsed fixtures for engine-level tests, as the analyzer and fix do.</summary>
internal static class TestSemanticModels
{
    private static readonly Lazy<ImmutableArray<MetadataReference>> References =
        new(
            static () =>
                TestReferenceAssemblies.Net110
                    .ResolveAsync(LanguageNames.CSharp, CancellationToken.None)
                    .GetAwaiter()
                    .GetResult()
        );

    /// <summary>Returns the semantic model of a tree compiled alone against the .NET 11 reference assemblies.</summary>
    internal static SemanticModel Create(SyntaxTree tree) =>
        CSharpCompilation
            .Create(
                "Test",
                [tree],
                References.Value,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
            )
            .GetSemanticModel(tree);
}
