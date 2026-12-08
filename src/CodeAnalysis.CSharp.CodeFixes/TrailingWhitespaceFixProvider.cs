using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(TrailingWhitespaceFixProvider))]
[Shared]
internal sealed class TrailingWhitespaceFixProvider : CodeFixProvider
{
    private const string Title = "Remove trailing whitespace";

    private static readonly ImmutableArray<string> StaticFixableDiagnosticIds =
        [DiagnosticIds.Asca0006TrailingWhitespace];

    public override ImmutableArray<string> FixableDiagnosticIds => StaticFixableDiagnosticIds;

    public override Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        Document document = context.Document;
        ImmutableArray<Diagnostic> diagnostics = context.Diagnostics;

        CodeAction codeAction =
            CodeAction.Create(
                Title,
                ct => FixDocumentAsync(document, diagnostics, ct),
                $"AndreiShenets.CodeAnalysis.{DiagnosticIds.Asca0006TrailingWhitespace}"
            );

        context.RegisterCodeFix(codeAction, diagnostics);

        return Task.CompletedTask;
    }

    public override FixAllProvider GetFixAllProvider() =>
        FixAllProvider.Create(
            static async (context, document, diagnostics) =>
                await FixDocumentAsync(document, diagnostics, context.CancellationToken).ConfigureAwait(false)
        );

    private static async Task<Document> FixDocumentAsync(
        Document document,
        ImmutableArray<Diagnostic> diagnostics,
        CancellationToken cancellationToken
    )
    {
        SourceText text =
            await document.GetTextAsync(cancellationToken)
                .ConfigureAwait(false);

        return document.WithText(
            text.WithChanges(
                diagnostics
                    .Select(static diagnostic => new TextChange(diagnostic.Location.SourceSpan, string.Empty))
                    .OrderBy(static change => change.Span.Start)
            )
        );
    }
}
