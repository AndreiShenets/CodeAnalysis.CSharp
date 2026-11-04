using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ParameterChoppingWidthExtensions
{
    extension(SyntaxToken first)
    {
        /// <summary>
        /// Predicts whether an inline nonempty parameter list's independent chopping leaves a fitting header.
        /// Measures from the supplied first token on that line through '(' with structural indentation.
        /// Empty, multiline or detached lists and protected opener trivia cannot supply this reduction.
        /// No parameter layout is generated, applied or requested.
        /// </summary>
        /// <example>At baseline 0 with max_line_length = 30:
        /// <code><![CDATA[
        /// // Input: delegate void D<T>(T first, T second);
        /// // Result: true; "delegate void D<T>(" fits.
        /// // Input: delegate System.Action LongDelegate<T>(T value);
        /// // Result: false; the retained prefix still exceeds 30.
        /// ]]></code></example>
        internal bool FitsAfterParameterChopping(
            ParameterListSyntax? parameters,
            FormattingOptions options,
            uint indentCount,
            CancellationToken cancellationToken
        )
        {
            if (parameters is not { Parameters.Count: > 0 }
                || !parameters.Span.IsSingleLine(parameters.SyntaxTree, cancellationToken)
                || !first.Span.ConnectsOnTheSameLineWith(
                    parameters.OpenParenToken.Span,
                    parameters.SyntaxTree,
                    cancellationToken
                )
                || parameters.OpenParenToken.TrailingTrivia.Any(static trivia =>
                    !trivia.IsKind(SyntaxKind.WhitespaceTrivia) && !trivia.IsKind(SyntaxKind.EndOfLineTrivia)
                )
            )
            {
                return false;
            }

            ulong indentationWidth = (ulong)indentCount * options.IndentSize;

            return indentationWidth < options.MaxLineLength
                && !first.IsLineLengthExceeded(
                    parameters.OpenParenToken,
                    options.MaxLineLength - (uint)indentationWidth,
                    options.IndentSize,
                    cancellationToken
                );
        }
    }
}
