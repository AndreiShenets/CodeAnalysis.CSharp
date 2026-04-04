using System;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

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
            SyntaxTree? syntaxTree = node.SyntaxTree;
            if (syntaxTree is null)
            {
                return string.Empty;
            }

            SourceText sourceText = syntaxTree.GetText(cancellationToken);
            TextLine line = sourceText.Lines.GetLineFromPosition(node.SpanStart);
            TextSpan prefixSpan = TextSpan.FromBounds(line.Start, node.SpanStart);
            string prefix = sourceText.ToString(prefixSpan);
            if (HasMultilineCommentInPrefix(prefixSpan))
            {
                return CreateIndentationPrefix(prefix.AsSpan());
            }

            return GetLeadingWhitespace(prefix);

            string GetLeadingWhitespace(string currentPrefix)
            {
                int index = 0;

                while (index < currentPrefix.Length)
                {
                    if (currentPrefix[index] is ' ' or '\t')
                    {
                        index++;
                        continue;
                    }

                    break;
                }

                return currentPrefix.Substring(0, index);
            }

            string CreateIndentationPrefix(ReadOnlySpan<char> currentPrefix)
            {
                char[] indentation = new char[currentPrefix.Length];
                for (int index = 0; index < currentPrefix.Length; index++)
                {
                    indentation[index] = currentPrefix[index] == '\t' ? '\t' : ' ';
                }

                return new string(indentation);
            }

            bool HasMultilineCommentInPrefix(TextSpan currentPrefixSpan)
            {
                SyntaxNode root = syntaxTree.GetRoot(cancellationToken);
                foreach (SyntaxTrivia trivia in root.DescendantTrivia(currentPrefixSpan, descendIntoTrivia: true))
                {
                    if (!trivia.IsKind(SyntaxKind.MultiLineCommentTrivia))
                    {
                        continue;
                    }

                    if (trivia.FullSpan.OverlapsWith(currentPrefixSpan)
                        && trivia.ToFullString().IndexOfAny(new[] { '\r', '\n' }) >= 0)
                    {
                        return true;
                    }
                }

                return false;
            }
        }
    }
}
