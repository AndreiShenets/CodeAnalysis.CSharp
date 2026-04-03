using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

public static class SpanExtensions
{
    extension(TextSpan span)
    {
        /// <summary>
        /// Checks if the beginning and the end of the span are on the same line
        /// </summary>
        internal bool IsMultiline(SyntaxTree? syntaxTree, CancellationToken cancellationToken)
        {
            // A protective instruction to not check at the usage places
            if (syntaxTree == null)
            {
                return false;
            }

            FileLinePositionSpan lineSpan = syntaxTree.GetLineSpan(span, cancellationToken);

            return lineSpan.StartLinePosition.Line != lineSpan.EndLinePosition.Line;
        }
    }
}
