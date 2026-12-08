using System.Collections.Immutable;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp;

/// <summary>
/// Reports a file whose end does not match <c>insert_final_newline</c>. An empty span marks where a newline is
/// missing; any other span marks text to remove.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class FinalNewlineAnalyzer : DiagnosticAnalyzer
{
    private static readonly ImmutableArray<DiagnosticDescriptor> StaticSupportedDiagnostics =
        [DiagnosticRules.FinalNewline];

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => StaticSupportedDiagnostics;

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxTreeAction(static context => AnalyzeTree(context));
    }

    private static void AnalyzeTree(SyntaxTreeAnalysisContext context)
    {
        bool? insertFinalNewline =
            context.Options
                .AnalyzerConfigOptionsProvider
                .GetOptions(context.Tree)
                .GetInsertFinalNewline();

        if (insertFinalNewline is null)
        {
            return;
        }

        SourceText text = context.Tree.GetText(context.CancellationToken);

        // An empty file has no line to end, and a file end that already matches needs no change.
        if (text.Length == 0
            || IsLineBreak(text[text.Length - 1]) == insertFinalNewline
        )
        {
            return;
        }

        TextSpan span =
            insertFinalNewline.Value
                ? FindMissingNewline(text)
                : FindFinalNewlines(text);

        context.ReportDiagnostic(
            Diagnostic.Create(
                DiagnosticRules.FinalNewline,
                Location.Create(context.Tree, span)
            )
        );
    }

    /// <summary>
    /// Returns the end of the file, or a whitespace-only last line: without it, the file ends with the line break
    /// before it.
    /// </summary>
    private static TextSpan FindMissingNewline(SourceText text)
    {
        TextSpan lastLine = text.Lines[text.Lines.Count - 1].Span;

        return string.IsNullOrWhiteSpace(text.ToString(lastLine))
            ? lastLine
            : new TextSpan(text.Length, length: 0);
    }

    /// <summary>Returns everything from the line break after the last line with content.</summary>
    private static TextSpan FindFinalNewlines(SourceText text)
    {
        int start = text.Length;

        while (start > 0 && char.IsWhiteSpace(text[start - 1]))
        {
            start--;
        }

        while (!IsLineBreak(text[start]))
        {
            start++;
        }

        return TextSpan.FromBounds(start, text.Length);
    }

    private static bool IsLineBreak(char character) => character is '\r' or '\n';
}
