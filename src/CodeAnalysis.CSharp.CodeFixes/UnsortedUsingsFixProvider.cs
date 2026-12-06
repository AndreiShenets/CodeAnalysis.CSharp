using System.Collections.Generic;
using System.Composition;
using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Rules;
using AndreiShenets.CodeAnalysis.CSharp.UsingDirectives;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(UnsortedUsingsFixProvider))]
[Shared]
internal sealed class UnsortedUsingsFixProvider()
    : UsingDirectiveFixProvider(DiagnosticIds.Asca0003UnsortedUsings, "Sort usings")
{
    /// <summary>Rewrites the whole list: each using moves with its comments to its own line, without blank lines.</summary>
    protected override IEnumerable<TextChange> GetChanges(
        SyntaxList<UsingDirectiveSyntax> usings,
        ISet<UsingDirectiveSyntax> reported,
        SourceText text
    )
    {
        UsingDirectiveSyntax first = usings[0];
        UsingDirectiveSyntax last = usings[usings.Count - 1];

        int start = first.GetAttachedPart().Start;

        // The text after the last using's own content, usually its line break, stays at the end of the list.
        int end = last.FullSpan.End;

        while (char.IsWhiteSpace(text[end - 1]))
        {
            end--;
        }

        IEnumerable<string> sorted =
            usings
                .OrderBy(static directive => directive, UsingDirectiveComparer.Instance)
                .Select(directive => GetMovedText(directive, first, start, text).TrimEnd());

        yield return new TextChange(TextSpan.FromBounds(start, end), string.Join(GetLineBreak(text), sorted));
    }

    private static string GetMovedText(
        UsingDirectiveSyntax directive,
        UsingDirectiveSyntax first,
        int firstStart,
        SourceText text
    ) =>
        directive == first
            ? text.ToString(TextSpan.FromBounds(firstStart, directive.FullSpan.End))
            : directive.GetLeadingTrivia().GetTextWithoutBlankLines()
                + text.ToString(TextSpan.FromBounds(directive.SpanStart, directive.FullSpan.End));

    private static string GetLineBreak(SourceText text)
    {
        TextLine line = text.Lines[0];

        return line.End == line.EndIncludingLineBreak
            ? "\n"
            : text.ToString(TextSpan.FromBounds(line.End, line.EndIncludingLineBreak));
    }
}
