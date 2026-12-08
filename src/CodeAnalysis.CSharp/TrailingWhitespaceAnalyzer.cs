using System.Collections.Immutable;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp;

/// <summary>
/// Reports whitespace at the end of a line when <c>trim_trailing_whitespace</c> is <c>true</c>. The span covers the
/// text to remove.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class TrailingWhitespaceAnalyzer : DiagnosticAnalyzer
{
    private static readonly ImmutableArray<DiagnosticDescriptor> StaticSupportedDiagnostics =
        [DiagnosticRules.TrailingWhitespace];

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => StaticSupportedDiagnostics;

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxTreeAction(static context => AnalyzeTree(context));
    }

    private static void AnalyzeTree(SyntaxTreeAnalysisContext context)
    {
        if (
            !context.Options
                .AnalyzerConfigOptionsProvider
                .GetOptions(context.Tree)
                .GetTrimTrailingWhitespace()
        )
        {
            return;
        }

        SyntaxNode root = context.Tree.GetRoot(context.CancellationToken);

        // A stray quote can make string contents look like code.
        if (root.ContainsParserErrors())
        {
            return;
        }

        SourceText text = context.Tree.GetText(context.CancellationToken);

        foreach (TextLine line in text.Lines)
        {
            int start = line.End;

            while (
                start > line.Start
                && char.IsWhiteSpace(text[start - 1])
            )
            {
                start--;
            }

            if (start == line.End
                || JoinsLineBreaks(text, start, line.End)
                || IsProtected(root, line, start)
            )
            {
                continue;
            }

            context.ReportDiagnostic(
                Diagnostic.Create(
                    DiagnosticRules.TrailingWhitespace,
                    Location.Create(
                        context.Tree,
                        TextSpan.FromBounds(start, line.End)
                    )
                )
            );
        }
    }

    /// <summary>Without the whitespace between them, a bare CR and an LF become one line break.</summary>
    private static bool JoinsLineBreaks(SourceText text, int start, int end) =>
        start > 0
        && text[start - 1] == '\r'
        && end < text.Length
        && text[end] == '\n';

    /// <summary>Returns whether the whitespace belongs to string contents or <c>#if</c>-disabled code.</summary>
    private static bool IsProtected(SyntaxNode root, TextLine line, int start)
    {
        SyntaxToken token = root.FindToken(start);

        if (!token.Span.Contains(start))
        {
            return root.FindTrivia(start)
                .IsKind(SyntaxKind.DisabledTextTrivia);
        }

        // The rest of a multiline raw string's opening line is not part of its value.
        bool followsRawStringOpener =
            token.SpanStart >= line.Start
            && token.Kind()
                is SyntaxKind.MultiLineRawStringLiteralToken
                or SyntaxKind.Utf8MultiLineRawStringLiteralToken
                or SyntaxKind.InterpolatedMultiLineRawStringStartToken;

        return !followsRawStringOpener;
    }
}
