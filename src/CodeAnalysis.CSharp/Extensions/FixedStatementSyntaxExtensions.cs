using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class FixedStatementSyntaxExtensions
{
    extension(FixedStatementSyntax node)
    {
        /// <summary>
        /// Places the fixed statement's parentheses, declaration start and embedded statement.
        /// Joins a whitespace-only <c>fixed</c>/<c>(</c> break with one space; protective trivia keeps <c>(</c>
        /// on its own line at the statement baseline + 1, where the parentheses then take their baseline.
        /// The body always starts its own line: a block or a stacked fixed statement at the statement baseline,
        /// any other statement, including an empty one, at baseline + 1.
        /// Removes blank lines at these boundaries; standalone comments use the following part's baseline.
        /// </summary>
        /// <remarks>
        /// An authored break after <c>(</c> or before <c>)</c> separates both, using baseline + 1 and baseline.
        /// A multiline declaration puts <c>)</c> on its own line and also starts the declaration on its own line,
        /// unless it already starts exactly one indentation level after a line-leading <c>fixed</c>, so its
        /// continuation lines align with it. Finally, an over-width header line breaks after <c>(</c> and
        /// before <c>)</c> unless the declaration follows a narrow left part.
        /// The containing owner places the statement start; declaration, block and nested statement interiors
        /// remain unchanged.
        /// </remarks>
        /// <example>With statement level 2 and default options:
        /// <code>
        /// // Before:
        ///         fixed
        ///             (int* p = a) *p = 0;
        /// // After (Changed = true):
        ///         fixed (int* p = a)
        ///             *p = 0;
        /// // Before:
        ///         fixed (int* p = a)
        ///             fixed (int* q = b)
        ///             {
        ///             }
        /// // After (Changed = true; the nested fixed places its own body):
        ///         fixed (int* p = a)
        ///         fixed (int* q = b)
        ///         {
        ///         }
        /// // Before:
        ///         fixed (int* p = a,
        ///             q = b) *p = *q;
        /// // After (Changed = true; the declaration interior is unchanged):
        ///         fixed (
        ///             int* p = a,
        ///             q = b
        ///         )
        ///             *p = *q;
        /// </code>
        /// </example>
        internal (FixedStatementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);
            bool leading = indentationWalker.IsLeading(node);

            (SyntaxTriviaList trailing, SyntaxTriviaList leadingTrivia, bool joined) =
                node.FixedKeyword.JoinWhitespaceOnlyBoundary(
                    node.OpenParenToken,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            FixedStatementSyntax result =
                joined
                    ? node.WithFixedKeyword(node.FixedKeyword.WithTrailingTrivia(trailing))
                        .WithOpenParenToken(node.OpenParenToken.WithLeadingTrivia(leadingTrivia))
                    : node;

            bool multilineDeclaration = node.Declaration.WillBeMultiline(options, indentationWalker, cancellationToken);

            // A declaration one level after a line-leading 'fixed' aligns with its continuation lines.
            bool declarationAligned =
                leading
                && result.Declaration.GetFirstToken().StartsOneIndentLevelAfter(
                    result.FixedKeyword,
                    options,
                    cancellationToken
                );

            // Protective trivia keeps '(' below the keyword, moving the parentheses one level in.
            uint parenIndentCount =
                result.FixedKeyword.Span.ConnectsOnTheSameLineWith(
                    result.OpenParenToken.Span,
                    result.SyntaxTree,
                    cancellationToken
                )
                    ? indentCount
                    : indentCount + 1;

            (result, bool openerChanged) =
                result.ReformatBoundaries(
                    [result.FixedKeyword, result.OpenParenToken],
                    BoundaryLayout.Structural(parenIndentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            // A guarded '(' moved one level in can push its inline declaration over the limit, which then breaks.
            multilineDeclaration |=
                parenIndentCount != indentCount
                && result.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                    result.Declaration.GetFirstToken().Span,
                    result.SyntaxTree,
                    cancellationToken
                )
                && indentationWalker.IsMaxLineLengthExceeded(node, result, result.OpenParenToken, options);

            // An authored break before ')' keeps the parentheses separated, so a single-line declaration starts its own
            // line too.
            bool closerBreakAuthored =
                !result.Declaration.GetLastToken().Span.ConnectsOnTheSameLineWith(
                    result.CloseParenToken.Span,
                    result.SyntaxTree,
                    cancellationToken
                );

            (result, bool declarationChanged) =
                result.ReformatBoundaries(
                    [result.OpenParenToken, result.Declaration],
                    BoundaryLayout.Structural(
                        parenIndentCount + 1,
                        breakRequired:
                            multilineDeclaration
                                ? !declarationAligned
                                : closerBreakAuthored
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            // A separated ')' balances a separated declaration.
            bool closerSeparated =
                multilineDeclaration
                || closerBreakAuthored
                || !result.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                    result.Declaration.GetFirstToken().Span,
                    result.SyntaxTree,
                    cancellationToken
                );

            (result, bool closerChanged) =
                result.ReformatBoundaries(
                    [result.Declaration, result.CloseParenToken],
                    BoundaryLayout.Structural(parenIndentCount, breakRequired: closerSeparated),
                    options,
                    newLine,
                    cancellationToken
                );

            // Stacked fixed statements share the outer statement's baseline.
            uint statementIndentCount =
                result.Statement is BlockSyntax or FixedStatementSyntax
                    ? indentCount
                    : indentCount + 1;

            (result, bool statementChanged) =
                result.ReformatBoundaries(
                    [result.CloseParenToken, result.Statement],
                    BoundaryLayout.Structural(statementIndentCount, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

            bool widthChanged = false;

            // Measured last: the body always starts its own line, so only the header line remains.
            if (result.CanBreakDeclarationForWidth(leading, options, cancellationToken)
                && (
                    // A header part that will join its breaks is measured on its joined line.
                    node.Declaration.WillJoinToOneLine(options, indentationWalker, cancellationToken)
                        ? indentationWalker.IsJoinedMaxLineLengthExceeded(
                            node,
                            result,
                            result.OpenParenToken,
                            result.CloseParenToken,
                            options
                        )
                        : indentationWalker.IsMaxLineLengthExceeded(node, result, options)
                )
            )
            {
                (result, bool declarationBroken) =
                    result.ReformatBoundaries(
                        [result.OpenParenToken, result.Declaration],
                        BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                (result, bool closerBroken) =
                    result.ReformatBoundaries(
                        [result.Declaration, result.CloseParenToken],
                        BoundaryLayout.Structural(indentCount, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                widthChanged = declarationBroken || closerBroken;
            }

            return (
                result,
                joined
                || openerChanged
                || declarationChanged
                || closerChanged
                || statementChanged
                || widthChanged
            );
        }

        /// <summary>
        /// Identifies an inline <c>fixed (declaration</c> header line whose width break would gain width: the
        /// declaration shares the <c>(</c> line, <c>(</c> shares the <c>fixed</c> line, and the code before the
        /// declaration is wider than one indentation level or the <c>fixed</c> does not lead its line.
        /// </summary>
        /// <example>With four-space indentation:
        /// <code>
        /// // fixed (int* p = a)  → true; "fixed (" is wider than one level
        /// // fixed (
        /// //     int* p = a      → false; the declaration already starts its own line
        /// </code></example>
        private bool CanBreakDeclarationForWidth(
            bool leading,
            FormattingOptions options,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken declarationStart = node.Declaration.GetFirstToken();

            bool openerInline =
                node.FixedKeyword.Span.ConnectsOnTheSameLineWith(
                    node.OpenParenToken.Span,
                    node.SyntaxTree,
                    cancellationToken
                );

            bool declarationInline =
                node.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                    declarationStart.Span,
                    node.SyntaxTree,
                    cancellationToken
                );

            return openerInline
                && declarationInline
                && !(leading && declarationStart.FollowsNarrowLeftPart(options, cancellationToken));
        }
    }

    extension(FixedStatementSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this fixed statement's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// fixed  ( int* p = a )  ;
        /// // After:
        /// fixed (int* p = a) ;
        /// ]]></code></example>
        internal (FixedStatementSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this fixed statement's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.FixedKeyword) => InlineSeparator.Space,
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ when left.Is(node.Declaration) => InlineSeparator.None,
                _ when left.Is(node.CloseParenToken) => InlineSeparator.Space,
                _ => null
            };
    }
}
