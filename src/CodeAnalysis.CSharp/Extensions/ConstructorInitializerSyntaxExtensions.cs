using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ConstructorInitializerSyntaxExtensions
{
    extension(ConstructorInitializerSyntax node)
    {
        /// <summary>Normalizes colon/keyword and keyword/opener boundaries at the flat initializer continuation level.</summary>
        /// <remarks>Preserves code-line separation and argument interiors; constructor placement supplies the baseline.</remarks>
        /// <example>At continuation level 2 with four spaces:
        /// <code>
        /// // Before:
        ///     C() :
        /// base // arguments
        /// () { }
        /// // After (initializer only):
        ///     C() :
        ///         base // arguments
        ///         () { }
        /// </code></example>
        internal (ConstructorInitializerSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint continuationIndentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (SyntaxTriviaList colonTrailing, bool colonChanged, SyntaxTriviaList keywordLeading, bool keywordLeadingChanged) =
                node.ColonToken.ReformatBoundaryTrivia(
                    node.ThisOrBaseKeyword,
                    BoundaryLayout.Structural(continuationIndentCount, false),
                    options,
                    newLine,
                    cancellationToken
                );

            (SyntaxTriviaList keywordTrailing, bool keywordTrailingChanged, SyntaxTriviaList openerLeading, bool openerChanged) =
                node.ThisOrBaseKeyword.ReformatBoundaryTrivia(
                    node.ArgumentList,
                    BoundaryLayout.Structural(continuationIndentCount, false),
                    options,
                    newLine,
                    cancellationToken
                );

            if (colonChanged)
            {
                node = node.WithColonToken(node.ColonToken.WithTrailingTrivia(colonTrailing));
            }

            if (keywordLeadingChanged)
            {
                node = node.WithThisOrBaseKeyword(node.ThisOrBaseKeyword.WithLeadingTrivia(keywordLeading));
            }

            if (keywordTrailingChanged)
            {
                node = node.WithThisOrBaseKeyword(node.ThisOrBaseKeyword.WithTrailingTrivia(keywordTrailing));
            }

            if (openerChanged)
            {
                node = node.WithArgumentList(node.ArgumentList.WithLeadingTrivia(openerLeading));
            }

            return (node, colonChanged || keywordLeadingChanged || keywordTrailingChanged || openerChanged);
        }
    }
}
