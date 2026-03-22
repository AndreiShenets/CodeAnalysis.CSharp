using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SyntaxNodeExtensions
{
    extension(SyntaxNode node)
    {
        internal bool IsMultiline(CancellationToken cancellationToken) =>
            node.SyntaxTree.IsMultiline(node.Span, cancellationToken);

        internal string GetLineIndentation(CancellationToken cancellationToken)
        {
            SyntaxTree syntaxTree = node.SyntaxTree;

            SourceText sourceText = syntaxTree.GetText(cancellationToken);
            TextLine line = sourceText.Lines.GetLineFromPosition(node.SpanStart);
            string lineText = line.ToString();

            int indentationLength = 0;
            while (indentationLength < lineText.Length && lineText[indentationLength] is ' ' or '\t')
            {
                indentationLength++;
            }

            return lineText.Substring(0, indentationLength);
        }
    }
}
