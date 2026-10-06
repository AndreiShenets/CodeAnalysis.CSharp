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
        internal uint GetOpeningLineIndentationWidth(FormattingOptions options, CancellationToken cancellationToken)
        {
            // Unsupported parents can use irregular indentation. Preserve its visual baseline,
            // not the opener's horizontal column or a rounded number of structural levels.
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

            return width;
        }

        internal (ParameterListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint indentationWidth,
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
                NormalizeBoundary(previous, child, indentationWidth + options.IndentSize, expanded && parameter);
                previous = child.IsNode ? child.AsNode()!.GetLastToken() : child.AsToken();
            }

            NormalizeBoundary(previous, node.CloseParenToken, indentationWidth, expanded);

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);

            void NormalizeBoundary(SyntaxToken preceding, SyntaxNodeOrToken following, uint indentation, bool required)
            {
                (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                    preceding.ReformatBoundaryTrivia(
                        following,
                        options,
                        indentCount: 0,
                        required,
                        newLine,
                        cancellationToken,
                        newLineAfterMultilineComment: false,
                        expectedIndentation: options.GetIndentationFromWidth(indentation)
                    );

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
