using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class UsingStatementSyntaxExtensions
{
    extension(UsingStatementSyntax node)
    {
        /// <summary>
        /// Places the using statement's keywords, parentheses, resource start and embedded statement.
        /// Joins whitespace-only <c>await</c>/<c>using</c> and <c>using</c>/<c>(</c> breaks with one space;
        /// protective trivia keeps <c>using</c> or <c>(</c> on its own line one level in, and the parentheses take
        /// that line's level. The body always starts its own line: a block or a stacked using statement at the
        /// statement baseline, any other statement, including an empty one, at baseline + 1.
        /// Removes blank lines at these boundaries; standalone comments use the following part's baseline.
        /// </summary>
        /// <remarks>
        /// The resource is either a declaration or an expression and is placed as one part. An authored break
        /// after <c>(</c> or before <c>)</c> separates both, using the parentheses baseline + 1 and baseline.
        /// A multiline resource puts <c>)</c> on its own line and also starts the resource on its own line,
        /// unless it already starts exactly one indentation level after its line-leading keyword. Finally, an
        /// over-width header line breaks after <c>(</c> and before <c>)</c> unless the resource follows a narrow
        /// left part; <c>using</c> never moves below <c>await</c> for width.
        /// The containing owner places the statement start; resource, block and nested statement interiors
        /// remain unchanged.
        /// </remarks>
        /// <example>With statement level 2 and default options:
        /// <code>
        /// // Before:
        ///         await
        ///             using (var a = A()) a.M();
        /// // After (Changed = true):
        ///         await using (var a = A())
        ///             a.M();
        /// // Before:
        ///         using (var a = A())
        ///             using (var b = B())
        ///             {
        ///             }
        /// // After (Changed = true; the nested using places its own body):
        ///         using (var a = A())
        ///         using (var b = B())
        ///         {
        ///         }
        /// // Before:
        ///         using (a
        ///             ?? b) a.M();
        /// // After (Changed = true; the resource interior is unchanged):
        ///         using (
        ///             a
        ///             ?? b
        ///         )
        ///             a.M();
        /// </code>
        /// </example>
        internal (UsingStatementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);
            bool leading = indentationWalker.IsLeading(node);
            SyntaxTriviaList space = SyntaxFactory.TriviaList(SyntaxFactory.Space);
            UsingStatementSyntax result = node;
            bool awaitChanged = false;
            uint keywordIndentCount = indentCount;

            if (result.AwaitKeyword.IsKind(SyntaxKind.AwaitKeyword))
            {
                (result, bool awaitJoined) =
                    result.JoinTokens(result.AwaitKeyword, result.UsingKeyword, space, cancellationToken);

                // Protective trivia keeps using below await, one level in.
                bool usingInline =
                    result.AwaitKeyword.Span.ConnectsOnTheSameLineWith(
                        result.UsingKeyword.Span,
                        result.SyntaxTree,
                        cancellationToken
                    );

                if (!usingInline)
                {
                    keywordIndentCount = indentCount + 1;
                    leading = true;
                }

                (result, bool keywordChanged) =
                    result.ReformatBoundaries(
                        [result.AwaitKeyword, result.UsingKeyword],
                        BoundaryLayout.Structural(keywordIndentCount, breakRequired: false),
                        options,
                        newLine,
                        cancellationToken
                    );

                awaitChanged = awaitJoined || keywordChanged;
            }

            (result, bool openerJoined) =
                result.JoinTokens(result.UsingKeyword, result.OpenParenToken, space, cancellationToken);

            // The keyword that starts the header line: using when guarded below await, otherwise the first one.
            SyntaxToken lineStart =
                keywordIndentCount == indentCount
                    ? result.GetFirstToken()
                    : result.UsingKeyword;

            bool multilineResource = node.GetResource().WillBeMultiline(options, indentationWalker, cancellationToken);

            // A resource one level after its line-leading keyword aligns with its continuation lines.
            bool resourceAligned =
                leading
                && result.GetResource().GetFirstToken().StartsOneIndentLevelAfter(
                    lineStart,
                    options,
                    cancellationToken
                );

            // Protective trivia keeps '(' below the keyword, moving the parentheses one level in.
            uint parenIndentCount =
                result.UsingKeyword.Span.ConnectsOnTheSameLineWith(
                    result.OpenParenToken.Span,
                    result.SyntaxTree,
                    cancellationToken
                )
                    ? keywordIndentCount
                    : keywordIndentCount + 1;

            (result, bool openerChanged) =
                result.ReformatBoundaries(
                    [result.UsingKeyword, result.OpenParenToken],
                    BoundaryLayout.Structural(parenIndentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            // A guarded '(' moved one level in can push its inline resource over the limit, which then breaks.
            multilineResource |=
                parenIndentCount != keywordIndentCount
                && result.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                    result.GetResource().GetFirstToken().Span,
                    result.SyntaxTree,
                    cancellationToken
                )
                && indentationWalker.IsMaxLineLengthExceeded(node, result, result.OpenParenToken, options);

            // An authored break before ')' keeps the parentheses separated, so a single-line resource starts its own
            // line too.
            bool closerBreakAuthored =
                !result.GetResource().GetLastToken().Span.ConnectsOnTheSameLineWith(
                    result.CloseParenToken.Span,
                    result.SyntaxTree,
                    cancellationToken
                );

            (result, bool resourceChanged) =
                result.ReformatBoundaries(
                    [result.OpenParenToken, result.GetResource()],
                    BoundaryLayout.Structural(
                        parenIndentCount + 1,
                        breakRequired:
                            multilineResource
                                ? !resourceAligned
                                : closerBreakAuthored
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            // A separated ')' balances a separated resource.
            bool closerSeparated =
                multilineResource
                || closerBreakAuthored
                || !result.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                    result.GetResource().GetFirstToken().Span,
                    result.SyntaxTree,
                    cancellationToken
                );

            (result, bool closerChanged) =
                result.ReformatBoundaries(
                    [result.GetResource(), result.CloseParenToken],
                    BoundaryLayout.Structural(parenIndentCount, breakRequired: closerSeparated),
                    options,
                    newLine,
                    cancellationToken
                );

            // Stacked using statements share the outer statement's baseline.
            uint statementIndentCount =
                result.Statement is BlockSyntax or UsingStatementSyntax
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

            // Measured last: the body always starts its own line, so only the header line remains. The ( line is
            // measured, which a guard can keep below await.
            if (result.CanBreakResourceForWidth(leading, options, cancellationToken)
                && (
                    // A header part that will join its breaks is measured on its joined line.
                    node.GetResource().WillJoinToOneLine(options, indentationWalker, cancellationToken)
                        ? indentationWalker.IsJoinedMaxLineLengthExceeded(
                            node,
                            result,
                            result.OpenParenToken,
                            result.CloseParenToken,
                            options
                        )
                        : indentationWalker.IsMaxLineLengthExceeded(node, result, result.OpenParenToken, options)
                )
            )
            {
                (result, bool resourceBroken) =
                    result.ReformatBoundaries(
                        [result.OpenParenToken, result.GetResource()],
                        BoundaryLayout.Structural(parenIndentCount + 1, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                (result, bool closerBroken) =
                    result.ReformatBoundaries(
                        [result.GetResource(), result.CloseParenToken],
                        BoundaryLayout.Structural(parenIndentCount, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                widthChanged = resourceBroken || closerBroken;
            }

            return (
                result,
                awaitChanged
                || openerJoined
                || openerChanged
                || resourceChanged
                || closerChanged
                || statementChanged
                || widthChanged
            );
        }

        /// <summary>Returns the statement's resource: its declaration, or otherwise its expression.</summary>
        /// <example>
        /// <c>using (var a = A())</c> returns <c>var a = A()</c>; <c>using (a)</c> returns <c>a</c>.
        /// </example>
        private SyntaxNode GetResource() => (SyntaxNode?)node.Declaration ?? node.Expression!;

        /// <summary>
        /// Joins a whitespace-only break between two of the statement's adjacent tokens with the separator.
        /// Protective trivia leaves the boundary unchanged; other trivia is unchanged.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before (one-space separator):
        /// using
        ///     (a)
        /// // After (Changed = true):
        /// using (a)
        /// // Before (empty separator):
        /// using (a
        /// )
        /// // After (Changed = true):
        /// using (a)
        /// </code>
        /// <c>using // keep</c> followed by <c>(a)</c> is unchanged.
        /// </example>
        private (UsingStatementSyntax Node, bool Changed) JoinTokens(
            SyntaxToken first,
            SyntaxToken second,
            SyntaxTriviaList separator,
            CancellationToken cancellationToken
        )
        {
            (SyntaxTriviaList trailing, SyntaxTriviaList leadingTrivia, bool joined) =
                first.JoinWhitespaceOnlyBoundary(second, separator, cancellationToken);

            return joined
                ? (
                    node.ReplaceTokens(
                        [first, second],
                        (original, _) =>
                            original == first
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leadingTrivia)
                    ),
                    true
                )
                : (node, false);
        }

        /// <summary>
        /// Identifies an inline <c>using (resource</c> header line whose width break would gain width: the
        /// resource shares the <c>(</c> line, <c>(</c> shares the <c>using</c> line, and the code before the
        /// resource is wider than one indentation level or the statement does not lead its line.
        /// </summary>
        /// <example>With four-space indentation:
        /// <code>
        /// // using (var a = A())  → true; "using (" is wider than one level
        /// // using (
        /// //     var a = A()      → false; the resource already starts its own line
        /// </code></example>
        private bool CanBreakResourceForWidth(
            bool leading,
            FormattingOptions options,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken resourceStart = node.GetResource().GetFirstToken();

            bool openerInline =
                node.UsingKeyword.Span.ConnectsOnTheSameLineWith(
                    node.OpenParenToken.Span,
                    node.SyntaxTree,
                    cancellationToken
                );

            bool resourceInline =
                node.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                    resourceStart.Span,
                    node.SyntaxTree,
                    cancellationToken
                );

            return openerInline
                && resourceInline
                && !(leading && resourceStart.FollowsNarrowLeftPart(options, cancellationToken));
        }
    }

    extension(UsingStatementSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this using statement's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// await  using  ( c )  { }
        /// // After:
        /// await using (c) { }
        /// ]]></code></example>
        internal (UsingStatementSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this using statement's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.UsingKeyword) => InlineSeparator.Space,
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ when left.Is(node.Expression) => InlineSeparator.None,
                _ when left.Is(node.Declaration) => InlineSeparator.None,
                _ when left.Is(node.CloseParenToken) => InlineSeparator.Space,
                _ when left.Is(node.AwaitKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}
