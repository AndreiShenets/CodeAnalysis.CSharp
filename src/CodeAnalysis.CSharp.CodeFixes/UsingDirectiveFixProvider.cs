using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.UsingDirectives;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.CodeFixes;

/// <summary>
/// Fixes the usings that diagnostics mark with one batch of text changes per document. Only reported usings change,
/// so suppressed ones stay.
/// </summary>
internal abstract class UsingDirectiveFixProvider(string diagnosticId, string title) : CodeFixProvider
{
    public sealed override ImmutableArray<string> FixableDiagnosticIds { get; } = [diagnosticId];

    public sealed override Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        Document document = context.Document;
        ImmutableArray<Diagnostic> diagnostics = context.Diagnostics;

        CodeAction codeAction =
            CodeAction.Create(
                title,
                ct => FixDocumentAsync(document, diagnostics, ct),
                $"AndreiShenets.CodeAnalysis.{diagnosticId}"
            );

        context.RegisterCodeFix(codeAction, diagnostics);

        return Task.CompletedTask;
    }

    public sealed override FixAllProvider GetFixAllProvider() =>
        FixAllProvider.Create(
            async (context, document, diagnostics) =>
                diagnostics.IsEmpty
                    ? null
                    : await FixDocumentAsync(document, diagnostics, context.CancellationToken).ConfigureAwait(false)
        );

    /// <summary>Returns the changes for one using list, given its reported usings.</summary>
    protected abstract IEnumerable<TextChange> GetChanges(
        SyntaxList<UsingDirectiveSyntax> usings,
        ISet<UsingDirectiveSyntax> reported,
        SourceText text,
        string lineEnding
    );

    private async Task<Document> FixDocumentAsync(
        Document document,
        ImmutableArray<Diagnostic> diagnostics,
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

        string lineEnding =
            document.Project
                .AnalyzerOptions
                .AnalyzerConfigOptionsProvider
                .GetOptions(root.SyntaxTree)
                .ToFormattingOptions()
                .GetLineEnding(root, cancellationToken);

        IEnumerable<TextChange> changes =
            diagnostics
                .Select(diagnostic => root.FindUsing(diagnostic.Location.SourceSpan))
                .OfType<UsingDirectiveSyntax>()
                .GroupBy(static directive => directive.Parent!)
                .SelectMany(
                    list =>
                        GetChanges(
                            list.Key.GetUsings(),
                            new HashSet<UsingDirectiveSyntax>(list),
                            text,
                            lineEnding
                        )
                )
                .OrderBy(static change => change.Span.Start);

        return document.WithText(text.WithChanges(changes));
    }
}
