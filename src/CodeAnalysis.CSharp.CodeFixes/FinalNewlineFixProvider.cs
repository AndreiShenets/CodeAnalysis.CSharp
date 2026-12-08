using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(FinalNewlineFixProvider))]
[Shared]
internal sealed class FinalNewlineFixProvider : CodeFixProvider
{
    private const string Title = "Fix final newline";

    private static readonly ImmutableArray<string> StaticFixableDiagnosticIds = [DiagnosticIds.Asca0004FinalNewline];

    public override ImmutableArray<string> FixableDiagnosticIds => StaticFixableDiagnosticIds;

    public override Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        Document document = context.Document;
        Diagnostic diagnostic = context.Diagnostics[0];

        CodeAction codeAction =
            CodeAction.Create(
                Title,
                ct => FixDocumentAsync(document, diagnostic, ct),
                $"AndreiShenets.CodeAnalysis.{DiagnosticIds.Asca0004FinalNewline}"
            );

        context.RegisterCodeFix(codeAction, diagnostic);

        return Task.CompletedTask;
    }

    public override FixAllProvider GetFixAllProvider() =>
        FixAllProvider.Create(
            static async (context, document, diagnostics) =>
                diagnostics.IsEmpty
                    ? null
                    : await FixDocumentAsync(document, diagnostics[0], context.CancellationToken).ConfigureAwait(false)
        );

    /// <summary>Inserts a line break at an empty diagnostic span and removes the text of any other.</summary>
    private static async Task<Document> FixDocumentAsync(
        Document document,
        Diagnostic diagnostic,
        CancellationToken cancellationToken
    )
    {
        SyntaxNode? root =
            await document.GetSyntaxRootAsync(cancellationToken)
                .ConfigureAwait(false);

        if (root is null)
        {
            return document;
        }

        SourceText text =
            await document.GetTextAsync(cancellationToken)
                .ConfigureAwait(false);

        TextSpan span = diagnostic.Location.SourceSpan;

        string replacement =
            span.IsEmpty
                ? document.Project
                    .AnalyzerOptions
                    .AnalyzerConfigOptionsProvider
                    .GetOptions(root.SyntaxTree)
                    .ToFormattingOptions()
                    .GetLineEnding(root, cancellationToken)
                : string.Empty;

        return document.WithText(text.Replace(span, replacement));
    }
}
