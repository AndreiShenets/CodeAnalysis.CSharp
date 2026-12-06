using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Rules;
using AndreiShenets.CodeAnalysis.CSharp.UsingDirectives;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp;

/// <summary>
/// Reports usings that the compiler considers unused (CS8019, the source of IDE0005). The compiler stays silent when
/// documentation comments are not parsed, as in a build without <c>GenerateDocumentationFile</c>, so such a project is
/// checked through an in-memory copy that parses them.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class UnusedUsingAnalyzer
    : DiagnosticAnalyzer
{
    private const string CompilerUnusedUsingId = "CS8019";

    private static readonly ImmutableArray<DiagnosticDescriptor> StaticSupportedDiagnostics =
        [DiagnosticRules.UnusedUsing];

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => StaticSupportedDiagnostics;

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(
            static context =>
            {
                Compilation compilation = context.Compilation;
                CancellationToken cancellationToken = context.CancellationToken;

                Lazy<DocumentedCopy> documentedCopy = new(() => DocumentedCopy.Create(compilation, cancellationToken));

                context.RegisterSemanticModelAction(modelContext => AnalyzeTree(modelContext, documentedCopy));
            }
        );
    }

    private static void AnalyzeTree(SemanticModelAnalysisContext context, Lazy<DocumentedCopy> documentedCopy)
    {
        SyntaxTree tree = context.SemanticModel.SyntaxTree;
        SyntaxNode root = tree.GetRoot(context.CancellationToken);

        // Disabled code may need a using that looks unused for the current target.
        if (!HasUsings(root) || HasDisabledCode(root))
        {
            return;
        }

        SemanticModel model =
            tree.Options.DocumentationMode
            == DocumentationMode.None
                ? documentedCopy.Value.GetSemanticModel(tree)
                : context.SemanticModel;

        ImmutableArray<Diagnostic> diagnostics = model.GetDiagnostics(cancellationToken: context.CancellationToken);

        if (diagnostics.Any(IsCompileError))
        {
            return;
        }

        List<UsingDirectiveSyntax> unused = FindUnused(root, diagnostics);

        if (unused.Any(IsGlobal))
        {
            HashSet<TextSpan> unusedInProject = FindUnusedInProject(model, context.CancellationToken);

            unused.RemoveAll(
                directive =>
                    IsGlobal(directive)
                    && !unusedInProject.Contains(directive.Span)
            );
        }

        foreach (UsingDirectiveSyntax directive in unused)
        {
            context.ReportDiagnostic(
                Diagnostic.Create(DiagnosticRules.UnusedUsing, Location.Create(tree, directive.Span))
            );
        }
    }

    private static List<UsingDirectiveSyntax> FindUnused(SyntaxNode root, ImmutableArray<Diagnostic> diagnostics)
    {
        List<UsingDirectiveSyntax> unused = [];

        foreach (Diagnostic diagnostic in diagnostics)
        {
            if (diagnostic.Id == CompilerUnusedUsingId
                && root.FindUsing(diagnostic.Location.SourceSpan) is { } directive
            )
            {
                unused.Add(directive);
            }
        }

        return unused;
    }

    /// <summary>
    /// Returns the file's usings that no project file needs, or none when another file has disabled code or compile
    /// errors. Per-file diagnostics cannot answer this: once another file was analyzed, they miss global usings needed
    /// only by declarations elsewhere, such as field types.
    /// </summary>
    private static HashSet<TextSpan> FindUnusedInProject(SemanticModel model, CancellationToken cancellationToken)
    {
        Compilation compilation = model.Compilation;

        if (compilation.SyntaxTrees
            .Any(tree => HasDisabledCode(tree.GetRoot(cancellationToken)))
        )
        {
            return [];
        }

        ImmutableArray<Diagnostic> diagnostics = compilation.GetDiagnostics(cancellationToken);

        if (diagnostics.Any(IsCompileError))
        {
            return [];
        }

        return
            [
                .. diagnostics
                    .Where(
                        diagnostic =>
                            diagnostic.Id == CompilerUnusedUsingId
                            && diagnostic.Location.SourceTree == model.SyntaxTree
                    )
                    .Select(static diagnostic => diagnostic.Location.SourceSpan)
            ];
    }

    private static bool HasUsings(SyntaxNode root) =>
        root
            .DescendantNodesAndSelf(
                static node =>
                    node
                        is CompilationUnitSyntax
                        or BaseNamespaceDeclarationSyntax
            )
            .Any(static node => node is UsingDirectiveSyntax);

    private static bool HasDisabledCode(SyntaxNode root) =>
        root.ContainsDirectives
        && root.DescendantTrivia()
            .Any(static trivia => trivia.IsKind(SyntaxKind.DisabledTextTrivia));

    // The default severity ignores warnings that the project treats as errors.
    private static bool IsCompileError(Diagnostic diagnostic) =>
        diagnostic.DefaultSeverity
        == DiagnosticSeverity.Error;

    private static bool IsGlobal(UsingDirectiveSyntax directive) =>
        directive.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword);

    /// <summary>The same project with documentation comments parsed, so the compiler tracks using usage.</summary>
    private sealed class DocumentedCopy
    {
        private readonly Compilation _compilation;
        private readonly Dictionary<SyntaxTree, SyntaxTree> _copies;

        private DocumentedCopy(Compilation compilation, Dictionary<SyntaxTree, SyntaxTree> copies)
        {
            _compilation = compilation;
            _copies = copies;
        }

        internal static DocumentedCopy Create(Compilation compilation, CancellationToken cancellationToken)
        {
            (SyntaxTree Original, SyntaxTree Copy)[] trees =
                compilation.SyntaxTrees
                    .AsParallel()
                    .AsOrdered()
                    .WithCancellation(cancellationToken)
                    .Select(tree => (tree, Parse(tree, cancellationToken)))
                    .ToArray();

            return new DocumentedCopy(
                compilation.RemoveAllSyntaxTrees()
                    .AddSyntaxTrees(trees.Select(static tree => tree.Copy)),
                trees.ToDictionary(static tree => tree.Original, static tree => tree.Copy)
            );
        }

        // RS1030 asks to reuse the analyzed compilation's model, which cannot answer for this copy.
#pragma warning disable RS1030

        internal SemanticModel GetSemanticModel(SyntaxTree original)
            => _compilation.GetSemanticModel(_copies[original]);

#pragma warning restore RS1030

        private static SyntaxTree Parse(SyntaxTree tree, CancellationToken cancellationToken) =>
            CSharpSyntaxTree.ParseText(
                tree.GetText(cancellationToken),
                ((CSharpParseOptions)tree.Options).WithDocumentationMode(DocumentationMode.Parse),
                tree.FilePath,
                cancellationToken
            );
    }
}
