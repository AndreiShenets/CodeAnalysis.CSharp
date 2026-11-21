using System.IO;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

/// <summary>Reference assemblies that test fixtures compile against.</summary>
internal static class TestReferenceAssemblies
{
    // Replace with ReferenceAssemblies.Net.Net110 once Microsoft.CodeAnalysis.Testing provides it.
    internal static ReferenceAssemblies Net110 { get; } =
        new(
            "net11.0",
            new PackageIdentity("Microsoft.NETCore.App.Ref", "11.0.0"),
            Path.Combine("ref", "net11.0")
        );
}
