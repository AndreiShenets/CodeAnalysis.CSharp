using System.Collections.Immutable;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp;

/// <summary>
/// Reports each file whose encoding differs from the configured UTF-8 charset. It runs at the end of the compilation,
/// so not while typing: the Roslyn language server gives every open file a UTF-8 encoding with a BOM (dotnet/roslyn#63583).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class CharsetAnalyzer
    : DiagnosticAnalyzer
{
    private static readonly ImmutableArray<DiagnosticDescriptor> StaticSupportedDiagnostics =
        [DiagnosticRules.UnexpectedCharset];

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => StaticSupportedDiagnostics;

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationAction(static context => AnalyzeCompilation(context));
    }

    private static void AnalyzeCompilation(CompilationAnalysisContext context)
    {
        foreach (SyntaxTree tree in context.Compilation.SyntaxTrees)
        {
            string? charset =
                context.Options
                    .AnalyzerConfigOptionsProvider
                    .GetOptions(tree)
                    .GetUtf8Charset();

            if (charset is null
                || tree.Encoding is not { } encoding
                || encoding.Matches(charset)
            )
            {
                continue;
            }

            context.ReportDiagnostic(
                Diagnostic.Create(
                    DiagnosticRules.UnexpectedCharset,
                    Location.Create(tree, new TextSpan(0, 0)),
                    charset
                )
            );
        }
    }
}
