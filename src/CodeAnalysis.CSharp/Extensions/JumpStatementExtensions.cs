using System;
using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class JumpStatementExtensions
{
    extension<TNode>(TNode node) where TNode : StatementSyntax
    {
        /// <summary>
        /// Joins a whitespace-only break before the statement's terminating <c>;</c> with no space. Protective trivia
        /// keeps the terminator separated.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        ///         break
        ///             ;
        /// // After (Changed = true):
        ///         break;
        /// // Before and after (unchanged):
        ///         break // keep
        ///         ;
        /// </code></example>
        internal (TNode Node, bool Changed) JoinTerminator(CancellationToken cancellationToken)
        {
            SyntaxToken semicolon = node.GetLastToken();
            SyntaxToken preceding = semicolon.GetPreviousToken();

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                preceding.JoinWhitespaceOnlyBoundary(semicolon, default, cancellationToken);

            return joined
                ? (
                    node.ReplaceTokens(
                        [preceding, semicolon],
                        (original, _) =>
                            original == preceding
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    ),
                    true
                )
                : (node, false);
        }

        /// <summary>
        /// Formats a keyword jump with an optional label name (<c>break</c>, <c>continue</c>): joins a whitespace-only
        /// break before <c>;</c>, places a separated name at <paramref name="indentCount"/> + 1 and a protected
        /// standalone <c>;</c> at <paramref name="indentCount"/>, removing structural gaps. Authored keyword/name
        /// separation stays.
        /// </summary>
        /// <example>At statement baseline 2:
        /// <code>
        /// // Before:
        ///         continue
        ///
        ///                 outer
        ///             ;
        /// // After (Changed = true):
        ///         continue
        ///             outer;
        /// </code></example>
        internal (TNode Node, bool Changed) ReformatJumpStatement(
            Func<TNode, SyntaxToken> keyword,
            Func<TNode, SyntaxNode?> name,
            Func<TNode, SyntaxToken> semicolon,
            uint indentCount,
            FormattingOptions options,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (TNode result, bool joined) = node.JoinTerminator(cancellationToken);
            bool nameChanged = false;

            if (name(result) is not null)
            {
                (result, nameChanged) =
                    result.ReformatBoundaries(
                        new List<SyntaxNodeOrToken> { keyword(result), name(result) },
                        BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            SyntaxNodeOrToken last =
                name(result) is { } current
                    ? current
                    : keyword(result);

            (result, bool terminatorChanged) =
                result.ReformatBoundaries(
                    [last, semicolon(result)],
                    BoundaryLayout.Structural(indentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, joined || nameChanged || terminatorChanged);
        }
    }
}
