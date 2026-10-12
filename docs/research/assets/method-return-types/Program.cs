using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Emit;

// This is a parser/compilation inventory, not a formatter test or a proposed layout.
string source =
    """
    #nullable enable
    using System.Collections.Generic;
    using Alias = System.Int32;
    using var = System.Int32;
    using Pair = (int Left, int Right);
    using unsafe PointerAlias = int*;

    public class G<T> { }
    public unsafe class C
    {
        public C Identifier() => throw null!;
        public G<int> Generic() => throw null!;
        public System.Int32 Qualified() => throw null!;
        public global::C AliasQualified() => throw null!;
        public int Predefined() => throw null!;
        public void Void() { }
        public int[] Array() => throw null!;
        public int* Pointer() => throw null!;
        public int? NullableValue() => throw null!;
        public string? NullableReference() => throw null!;
        public (int Left, string Right) Tuple() => throw null!;
        public delegate*<int, void> FunctionPointer() => throw null!;
        public delegate* managed<int, void> ManagedFunctionPointer() => throw null!;
        public delegate* unmanaged[Cdecl]<int, void> UnmanagedFunctionPointer() => throw null!;
        public dynamic Dynamic() => throw null!;
        public nint NativeInt() => throw null!;
        public nuint NativeUInt() => throw null!;
        public Alias AliasName() => throw null!;
        public var VarAlias() => throw null!;
        public Pair TupleAlias() => throw null!;
        public PointerAlias PointerAliasName() => throw null!;
        public global::G<int> AliasQualifiedGeneric() => throw null!;
        public global::System.Int32 GlobalQualified() => throw null!;
        public Dictionary<int, string>.KeyCollection NestedGenericName() => throw null!;
        public int[][,] ArrayRanks() => throw null!;
        public (int, int)? NullableTuple() => throw null!;
        public int?[] ArrayOfNullable() => throw null!;
        public delegate*<int, void>[] ArrayOfFunctionPointers() => throw null!;
        public ref int Ref() => throw null!;
        public ref readonly int RefReadonly() => throw null!;
    }
    """;

CSharpParseOptions parseOptions = new(LanguageVersion.Latest);
PortableExecutableReference[] references =
    ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
    .Select(path => MetadataReference.CreateFromFile(path)).ToArray();

SyntaxTree tree = CSharpSyntaxTree.ParseText(source, parseOptions);
CSharpCompilation compilation =
    CSharpCompilation.Create(
        "ReturnTypeInventory",
        [tree],
        references,
        new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));

using MemoryStream image = new();
EmitResult emit = compilation.Emit(image);
if (!emit.Success)
{
    throw new InvalidOperationException(string.Join(Environment.NewLine, emit.Diagnostics));
}

Assembly assembly = typeof(TypeSyntax).Assembly;
Console.WriteLine($"Roslyn: {assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion}");
Console.WriteLine($"Language: {parseOptions.LanguageVersion}; source kind: {parseOptions.Kind}; unsafe: true");
Console.WriteLine($"Compiling fixture: emit succeeded; {emit.Diagnostics.Count(d => d.Severity == DiagnosticSeverity.Error)} errors");
Console.WriteLine("Concrete TypeSyntax classes: " + string.Join(", ", assembly.GetTypes()
    .Where(type => !type.IsAbstract && typeof(TypeSyntax).IsAssignableFrom(type))
    .Select(type => type.Name).Order()));
Console.WriteLine();
Console.WriteLine("Method | ReturnType.Kind | Direct children/tokens");

MethodDeclarationSyntax[] methods = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().ToArray();
foreach (MethodDeclarationSyntax method in methods)
{
    if (!ReferenceEquals(method.ReturnType.Parent, method))
    {
        throw new InvalidOperationException($"ReturnType is not a direct child: {method.Identifier}");
    }

    Console.WriteLine($"{method.Identifier} | {method.ReturnType.Kind()} | " +
        string.Join(", ", method.ReturnType.ChildNodesAndTokens().Select(part => part.Kind())));
}

SyntaxKind[] expectedKinds =
    [SyntaxKind.IdentifierName, SyntaxKind.GenericName, SyntaxKind.QualifiedName,
     SyntaxKind.AliasQualifiedName, SyntaxKind.PredefinedType, SyntaxKind.ArrayType,
     SyntaxKind.PointerType, SyntaxKind.NullableType, SyntaxKind.TupleType,
     SyntaxKind.FunctionPointerType, SyntaxKind.RefType];

if (!methods.Select(method => method.ReturnType.Kind()).ToHashSet().SetEquals(expectedKinds))
{
    throw new InvalidOperationException("The observed outer-kind set changed.");
}

// A syntactically accepted shape is not proof of a valid return-type use.
string[] nonCompilingSources =
    ["class C { scoped ref int M() => throw null; }",
     "class C { scoped int M() => throw null; }",
     "class C { var M() => throw null; }",
     "class G<T> { } class C { G<> M() => throw null; }",
     "class C { (int) M() => throw null; }",
     "class C { void? M() => throw null; }",
     "class C { int M( => 0; }"];

Console.WriteLine();
Console.WriteLine("Non-compiling context probes (must not expand the valid inventory):");
foreach (string invalidSource in nonCompilingSources)
{
    SyntaxTree invalidTree = CSharpSyntaxTree.ParseText(invalidSource, parseOptions);
    CSharpCompilation invalidCompilation = compilation.RemoveAllSyntaxTrees().AddSyntaxTrees(invalidTree);
    Diagnostic[] errors = invalidCompilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
    if (errors.Length == 0)
    {
        throw new InvalidOperationException($"Expected errors: {invalidSource}");
    }

    Console.WriteLine(invalidSource);
    string kinds =
        string.Join(", ", invalidTree.GetRoot().DescendantNodes()
            .OfType<MethodDeclarationSyntax>().Select(method => method.ReturnType.Kind()));

    Console.WriteLine("  method return kinds: " + (kinds.Length == 0 ? "(none)" : kinds));
    Console.WriteLine($"  parser errors: {invalidTree.GetDiagnostics().Count(d => d.Severity == DiagnosticSeverity.Error)}; compilation errors: " +
        string.Join(", ", errors.Select(d => d.Id).Distinct()));
}

// Bare syntax factories admit shapes that the method parser/semantic context rejects.
MethodDeclarationSyntax syntheticScoped =
    SyntaxFactory.MethodDeclaration(
        SyntaxFactory.ScopedType(SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.IntKeyword))), "M");

MethodDeclarationSyntax syntheticOmitted = SyntaxFactory.MethodDeclaration(SyntaxFactory.OmittedTypeArgument(), "M");
Console.WriteLine();
Console.WriteLine($"Synthetic factory only: {syntheticScoped.ReturnType.Kind()}, {syntheticOmitted.ReturnType.Kind()}");
Console.WriteLine($"PASS: {methods.Length} compiling methods, {expectedKinds.Length - 1} non-ref outer kinds, {nonCompilingSources.Length} rejected contexts.");
