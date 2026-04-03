using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SyntaxNodeExtensions
{
    extension(SyntaxNode node)
    {
        /// <summary>
        /// Checks if the beginning and the end of the node.Span are on the same line
        /// </summary>
        internal bool HasMultilineSpan(CancellationToken cancellationToken)
            => node.Span.IsMultiline(node.SyntaxTree, cancellationToken);

        /// <summary>
        /// Checks if the beginning and the end of the node.FullSpan are on the same line
        /// </summary>
        internal bool HasMultilineFullSpan(CancellationToken cancellationToken)
            => node.FullSpan.IsMultiline(node.SyntaxTree, cancellationToken);

#pragma warning disable IDE0060
        internal string GetLineIndentation(FormattingOptions formattingOptions, CancellationToken cancellationToken)
#pragma warning restore IDE0060
        {
            return string.Empty;
        }
    }
}
