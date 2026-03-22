using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SyntaxTreeExtensions
{
    extension(SyntaxTree syntaxTree)
    {
        internal bool AreOnSameLine(int leftPosition, int rightPosition, CancellationToken cancellationToken)
        {
            SourceText text = syntaxTree.GetText(cancellationToken);
            return text.Lines.GetLineFromPosition(leftPosition).LineNumber
                == text.Lines.GetLineFromPosition(rightPosition).LineNumber;
        }

        internal bool IsMultiline(TextSpan span, CancellationToken cancellationToken)
        {
            FileLinePositionSpan lineSpan = syntaxTree.GetLineSpan(span, cancellationToken);
            return lineSpan.StartLinePosition.Line != lineSpan.EndLinePosition.Line;
        }
    }
}
