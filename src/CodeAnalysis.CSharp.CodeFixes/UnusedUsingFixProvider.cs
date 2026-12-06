using System.Collections.Generic;
using System.Composition;
using AndreiShenets.CodeAnalysis.CSharp.Rules;
using AndreiShenets.CodeAnalysis.CSharp.UsingDirectives;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(UnusedUsingFixProvider))]
[Shared]
internal sealed class UnusedUsingFixProvider()
    : UsingDirectiveFixProvider(DiagnosticIds.Asca0002UnusedUsing, "Remove unused using")
{
    /// <summary>
    /// Removes each reported using with its attached comments. Blank lines after it also go when nothing but the
    /// container start or another blank line precedes it.
    /// </summary>
    protected override IEnumerable<TextChange> GetChanges(
        SyntaxList<UsingDirectiveSyntax> usings,
        ISet<UsingDirectiveSyntax> reported,
        SourceText text,
        string lineEnding
    )
    {
        // Content after a file-scoped namespace or an extern alias keeps its separating blank line.
        bool isAfterGap =
            usings[0].Parent
                is CompilationUnitSyntax { Externs.Count: 0 }
                or NamespaceDeclarationSyntax { Externs.Count: 0 };

        foreach (UsingDirectiveSyntax directive in usings)
        {
            if (!reported.Contains(directive))
            {
                isAfterGap = false;
                continue;
            }

            (int start, bool followsBlankLine) = directive.GetAttachedPart();

            isAfterGap =
                followsBlankLine
                || (isAfterGap && start == directive.FullSpan.Start);

            int end = directive.FullSpan.End;

            if (start
                != text.Lines
                    .GetLineFromPosition(start)
                    .Start
            )
            {
                // Code or a comment stays on this line, so its line break stays too.
                end -= GetLineBreakLength(directive);
            }
            else if (isAfterGap)
            {
                end = SkipBlankLines(directive, end);
            }

            yield return new TextChange(TextSpan.FromBounds(start, end), string.Empty);
        }
    }

    private static int GetLineBreakLength(UsingDirectiveSyntax directive)
    {
        SyntaxTriviaList trailing = directive.GetTrailingTrivia();

        return trailing.Count > 0
            && trailing[trailing.Count - 1].IsKind(SyntaxKind.EndOfLineTrivia)
            ? trailing[trailing.Count - 1].FullSpan.Length
            : 0;
    }

    private static int SkipBlankLines(UsingDirectiveSyntax directive, int position)
    {
        SyntaxToken next = directive.GetLastToken().GetNextToken(includeZeroWidth: true);

        foreach (SyntaxTrivia trivia in next.LeadingTrivia)
        {
            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                position = trivia.FullSpan.End;
            }
            else if (!trivia.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                break;
            }
        }

        return position;
    }
}
