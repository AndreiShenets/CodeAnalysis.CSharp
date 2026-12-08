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

    /// <summary>Registers one fix that formats the whole document.</summary>
    public override Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        Document document = context.Document;
        Diagnostic diagnostic = context.Diagnostics[0];

        CodeAction codeAction =
            CodeAction.Create(
                Title,
                ct => FixDocumentAsync(document, ct),
                $"AndreiShenets.CodeAnalysis.{DiagnosticIds.Asca0001StructuralHonesty}"
            );

        context.RegisterCodeFix(codeAction, diagnostic);

        return Task.CompletedTask;
    }

    private static async Task<Document> FixDocumentAsync(Document document, CancellationToken cancellationToken)
    {
        SyntaxNode? root =
            await document.GetSyntaxRootAsync(cancellationToken)
                .ConfigureAwait(false);

        if (root is null)
        {
            return document;
        }

        AnalyzerConfigOptions configOptions =
            document.Project
                .AnalyzerOptions
                .AnalyzerConfigOptionsProvider
                .GetOptions(root.SyntaxTree);

        SemanticModel? semanticModel =
            await document.GetSemanticModelAsync(cancellationToken)
                .ConfigureAwait(false);

        // The diagnostic comes from a semantic-model action, so a document it fires on has both.
        if (semanticModel is null)
        {
            return document;
        }

        SyntaxNode newRoot = root.Fix(configOptions, semanticModel, cancellationToken);

        if (ReferenceEquals(root, newRoot))
        {
            // No changes required.
            return document;
        }

        return document.WithSyntaxRoot(newRoot);
    }

    /// <summary>
    /// Fixes every document in scope once: one fix formats the whole document, so a document's diagnostics are
    /// never applied one by one or merged.
    /// </summary>
    public override FixAllProvider GetFixAllProvider() =>
        FixAllProvider.Create(
            static async (context, document, diagnostics) =>
                diagnostics.IsEmpty
                    ? null
                    : await FixDocumentAsync(document, context.CancellationToken).ConfigureAwait(false)
        );
}
