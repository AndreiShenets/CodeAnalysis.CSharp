using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class FormattingOptionsExtensions
{
    internal static string GetIndentation(this FormattingOptions formattingOptions, uint count)
        => formattingOptions.IndentStyle == IndentStyle.Tab
            ? new string('\t', (int)count)
            : new string(' ', (int)(count * formattingOptions.IndentSize));

    internal static string GetLineEnding(
        this FormattingOptions formattingOptions,
        SyntaxNode root,
        CancellationToken cancellationToken
    )
    {
        return formattingOptions.LineEnding switch
        {
            EndOfLine.Lf => "\n",
            EndOfLine.Cr => "\r",
            EndOfLine.CrLf => "\r\n",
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
            // SourceText also splits lines at U+0085, U+2028 and U+2029. They show up inside comments and
            // literals rather than as the file's line ending, so the inferred ending skips them.
            string lineBreak = sourceText.ToString(TextSpan.FromBounds(line.End, line.EndIncludingLineBreak));

            if (lineBreak is "\r\n" or "\n" or "\r")
            {
                return lineBreak;
            }
        }

        return "\n";
    }
}
