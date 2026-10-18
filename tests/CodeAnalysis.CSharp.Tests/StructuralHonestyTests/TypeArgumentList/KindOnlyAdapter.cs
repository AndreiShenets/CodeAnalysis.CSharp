using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeArgumentList;

// Test-only adapters are instantiated by the framework, not discovered as compiler extensions.
#pragma warning disable RS1001

// Deliberately supplies an established baseline and formats only the first target.
// Traversal, parent placement, width scheduling, and excluded-context discovery belong to integration tests.
public abstract class KindOnlyAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [DiagnosticRules.StructurallyHonestLayout];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxTreeAction(
            context =>
            {
                SyntaxNode root = context.Tree.GetRoot(context.CancellationToken);
                AnalyzerConfigOptions config = context.Options.AnalyzerConfigOptionsProvider.GetOptions(context.Tree);
                if (Reformat(root, config, context.CancellationToken).Changed)
                {
                    context.ReportDiagnostic(Diagnostic.Create(DiagnosticRules.StructurallyHonestLayout, root.GetLocation()));
                }
            }
        );
    }

    internal abstract (SyntaxNode Node, bool Changed) Reformat(SyntaxNode root, AnalyzerConfigOptions config, CancellationToken cancellationToken);
}

public class ListOnlyAnalyzer : KindOnlyAnalyzer
{
    protected virtual uint OpenerIndentCount => 1;

    internal override (SyntaxNode Node, bool Changed) Reformat(SyntaxNode root, AnalyzerConfigOptions config, CancellationToken cancellationToken)
    {
        TypeArgumentListSyntax target = root.DescendantNodes().OfType<TypeArgumentListSyntax>().First();
        FormattingOptions options = config.ToFormattingOptions();
        (TypeArgumentListSyntax node, bool changed) =
            target.Reformat(options, OpenerIndentCount, target.LessThanToken.IsMaxLineLengthExceeded(options, cancellationToken), options.CreateEndOfLineTrivia(root, cancellationToken), cancellationToken);

        return (changed ? root.ReplaceNode(target, node) : root, changed);
    }
}

public sealed class ContinuedListOnlyAnalyzer : ListOnlyAnalyzer
{
    protected override uint OpenerIndentCount => 2;
}

public sealed class KindOnlyFixProvider<TAnalyzer> : CodeFixProvider
    where TAnalyzer : KindOnlyAnalyzer, new()
{
    public override ImmutableArray<string> FixableDiagnosticIds => [DiagnosticIds.Asca0001StructuralHonesty];

    public override Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        context.RegisterCodeFix(
            CodeAction.Create("Format owned boundaries", ct => FixAsync(context.Document, ct), "KindOnly"),
            context.Diagnostics
        );
        return Task.CompletedTask;
    }

    private static async Task<Document> FixAsync(Document document, CancellationToken cancellationToken)
    {
        SyntaxNode root = (await document.GetSyntaxRootAsync(cancellationToken))!;
        AnalyzerConfigOptions config = document.Project.AnalyzerOptions.AnalyzerConfigOptionsProvider.GetOptions(root.SyntaxTree);
        return document.WithSyntaxRoot(new TAnalyzer().Reformat(root, config, cancellationToken).Node);
    }

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;
}
