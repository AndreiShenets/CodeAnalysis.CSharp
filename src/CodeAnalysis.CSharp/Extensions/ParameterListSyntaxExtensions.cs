using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ParameterListSyntaxExtensions
{
    extension(ParameterListSyntax node)
    {
        internal uint GetOpeningLineIndentCount(FormattingOptions options, CancellationToken cancellationToken)
        {
            SourceText text = node.SyntaxTree.GetText(cancellationToken);
            TextLine line = text.Lines.GetLineFromPosition(node.OpenParenToken.SpanStart);
            uint width = 0;

            for (int position = line.Start; position < node.OpenParenToken.SpanStart; position++)
            {
                char character = text[position];
                if (character is not (' ' or '\t'))
                {
                    break;
                }

                width += character == '\t' ? options.IndentSize : 1;
            }

            return width / options.IndentSize;
        }

        internal (ParameterListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint indentCount,
            bool expandForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.ContainsDiagnostics)
            {
                return (node, false);
            }

            bool expanded =
                !node.OpenParenToken.Span.ConnectsOnTheSameLineWith(node.CloseParenToken.Span, node.SyntaxTree, cancellationToken)
                || (expandForWidth && node.Parameters.Count > 0);

            // Collect edits against one source snapshot: adjacent boundaries can share a token,
            // but neither boundary may inspect replacement spans as though they were source spans.
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];
            SyntaxToken previous = node.OpenParenToken;

            foreach (SyntaxNodeOrToken child in node.Parameters.GetWithSeparators())
            {
                cancellationToken.ThrowIfCancellationRequested();
                bool parameter = child.IsNode;
                NormalizeBoundary(previous, child, indentCount + 1, expanded && parameter);
                previous = child.IsNode ? child.AsNode()!.GetLastToken() : child.AsToken();
            }

            NormalizeBoundary(previous, node.CloseParenToken, indentCount, expanded);

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);

            void NormalizeBoundary(SyntaxToken preceding, SyntaxNodeOrToken following, uint indentation, bool required)
            {
                (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                    preceding.ReformatBoundaryTrivia(following, options, indentation, required, newLine, cancellationToken,
                        newLineAfterMultilineComment: false);

                if (trailingChanged)
                {
                    SyntaxToken current = replacements.TryGetValue(preceding, out SyntaxToken replacement) ? replacement : preceding;
                    replacements[preceding] = current.WithTrailingTrivia(trailing);
                }

                if (leadingChanged)
                {
                    SyntaxToken first = following.IsNode ? following.AsNode()!.GetFirstToken() : following.AsToken();
                    SyntaxToken current = replacements.TryGetValue(first, out SyntaxToken replacement) ? replacement : first;
                    replacements[first] = current.WithLeadingTrivia(leading);
                }
            }
        }
    }
}
