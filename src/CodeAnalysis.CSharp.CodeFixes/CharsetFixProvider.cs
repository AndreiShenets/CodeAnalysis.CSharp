using System.Collections.Immutable;
using System.Composition;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.CodeFixes;

/// <summary>
/// Saves a Unicode file in the configured UTF-8 charset. A file in any other encoding is left alone: its code page is
/// a guess, and converting a wrong guess would corrupt the text.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(CharsetFixProvider))]
[Shared]
internal sealed class CharsetFixProvider : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [DiagnosticIds.Asca0005UnexpectedCharset];

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        Document document = context.Document;

        SourceText text =
            await document.GetTextAsync(context.CancellationToken)
                .ConfigureAwait(false);

        if (!IsUnicode(text.Encoding))
        {
            return;
        }

        CodeAction codeAction =
            CodeAction.Create(
                "Save in the configured charset",
                ct => FixDocumentAsync(document, ct),
                $"AndreiShenets.CodeAnalysis.{DiagnosticIds.Asca0005UnexpectedCharset}"
            );

        context.RegisterCodeFix(codeAction, context.Diagnostics);
    }

    public override FixAllProvider GetFixAllProvider() =>
        FixAllProvider.Create(
            async (context, document, diagnostics) =>
                diagnostics.IsEmpty
                    ? null
                    : await FixDocumentAsync(document, context.CancellationToken).ConfigureAwait(false)
        );

    private static async Task<Document> FixDocumentAsync(Document document, CancellationToken cancellationToken)
    {
        SyntaxTree? tree =
            await document.GetSyntaxTreeAsync(cancellationToken)
                .ConfigureAwait(false);

        SourceText text =
            await document.GetTextAsync(cancellationToken)
                .ConfigureAwait(false);

        if (tree is null
            || !IsUnicode(text.Encoding)
            || document.Project
                .AnalyzerOptions
                .AnalyzerConfigOptionsProvider
                .GetOptions(tree)
                .GetUtf8Charset() is not { } charset
        )
        {
            return document;
        }

        UTF8Encoding encoding = new(encoderShouldEmitUTF8Identifier: charset == Charset.Utf8Bom);

        return document.WithText(
            SourceText.From(
                text.ToString(),
                encoding,
                text.ChecksumAlgorithm
            )
        );
    }

    // UTF-8, UTF-16 and UTF-32. The last two are only detected by their BOM.
    private static bool IsUnicode(Encoding? encoding) =>
        encoding?.CodePage
            is 65001
            or 1200
            or 1201
            or 12000
            or 12001;
}
