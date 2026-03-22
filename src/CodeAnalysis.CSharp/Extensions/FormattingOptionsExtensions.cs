using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class FormattingOptionsExtensions
{
    internal static string GetSingleIndentation(this FormattingOptions formattingOptions)
        => formattingOptions.IndentStyle == IndentStyle.Tab
            ? "\t"
            : new string(' ', formattingOptions.IndentSize);

    internal static string GetLineEnding(
        this FormattingOptions formattingOptions,
        SyntaxNode root,
        CancellationToken cancellationToken
    )
    {
        return formattingOptions.LineEnding switch
        {
            "lf" => "\n",
            "cr" => "\r",
            "crlf" => "\r\n",
            _ => InferLineEnding(root.SyntaxTree, cancellationToken),
        };
    }

    internal static SyntaxTrivia CreateEndOfLineTrivia(
        this FormattingOptions formattingOptions,
        SyntaxNode root,
        CancellationToken cancellationToken
    )
        => SyntaxFactory.EndOfLine(formattingOptions.GetLineEnding(root, cancellationToken));

    private static string InferLineEnding(SyntaxTree? syntaxTree, CancellationToken cancellationToken)
    {
        if (syntaxTree is null)
        {
            return "\n";
        }

        SourceText sourceText = syntaxTree.GetText(cancellationToken);

        foreach (TextLine line in sourceText.Lines)
        {
            int lineBreakLength = line.EndIncludingLineBreak - line.End;
            if (lineBreakLength > 0)
            {
                return sourceText.ToString(TextSpan.FromBounds(line.End, line.EndIncludingLineBreak));
            }
        }

        return "\n";
    }
}
