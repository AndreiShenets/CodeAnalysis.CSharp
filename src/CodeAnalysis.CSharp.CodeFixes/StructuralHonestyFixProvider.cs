using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AndreiShenets.CodeAnalysis.CSharp.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(StructuralHonestyFixProvider))]
[Shared]
internal sealed class StructuralHonestyFixProvider : CodeFixProvider
{
    private const string Title = "Fix structural honesty";

    private static readonly ImmutableArray<string> StaticFixableDiagnosticIds =
        [DiagnosticIds.Asca0001StructuralHonesty];

    public override ImmutableArray<string> FixableDiagnosticIds => StaticFixableDiagnosticIds;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        SyntaxNode? root =
            await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);

        if (root is null)
        {
            return;
        }

        SyntaxNode? node = root.FindToken(context.Span.Start).Parent.FindNearestSupportedAncestor();

        if (node is null)
        {
            return;
        }

        Document document = context.Document;
        Diagnostic diagnostic = context.Diagnostics[0];

        CodeAction codeAction =
            CodeAction.Create(
                Title,
                ct => FixAsync(document, node, ct),
                $"AndreiShenets.CodeAnalysis.{DiagnosticIds.Asca0001StructuralHonesty}"
            );

        context.RegisterCodeFix(codeAction, diagnostic);
    }

    private static async Task<Document> FixAsync(
        Document document,
        SyntaxNode node,
        CancellationToken cancellationToken
    )
    {
        AnalyzerConfigOptions configOptions =
            document.Project.AnalyzerOptions.AnalyzerConfigOptionsProvider.GetOptions(node.SyntaxTree);

        SyntaxNode? root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

        if (root is null)
        {
            return document;
        }

        SemanticModel? semanticModel =
            await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);

        // The diagnostic comes from a semantic-model action, so a document it fires on has both.
        if (semanticModel is null)
        {
            return document;
        }

        SyntaxNode? newRoot = root.Fix(configOptions, semanticModel, cancellationToken);

        if (newRoot is null || ReferenceEquals(root, newRoot))
        {
            // No changes required.
            return document;
        }

        return document.WithSyntaxRoot(newRoot);
    }

    public override FixAllProvider GetFixAllProvider()
    {
        return WellKnownFixAllProviders.BatchFixer;
    }
}
