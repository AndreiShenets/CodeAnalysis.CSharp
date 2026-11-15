using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class TypeArgumentListSyntaxExtensions
{
    extension(TypeArgumentListSyntax node)
    {
        /// <summary>
        /// Formats list-owned layout at the opener's structural baseline, then chops a still-inline ordinary list
        /// whose current line is too long. Omitted-only lists collapse or keep protected arity instead and never
        /// expand for width. Opener placement belongs to the generic name; entry interiors keep their owners.
        /// </summary>
        /// <remarks>Width is measured on the opener's current line in its available parent context, ending at a
        /// following argument opener that its host predicts will break, so value arguments chop first.</remarks>
        /// <example>At field level 1 and max_line_length = 26:
        /// <code><![CDATA[
        /// // Before:
        ///     System.Tuple<int, long>
        ///         value;
        ///     System.Type type =
        ///         typeof(System.Tuple<
        ///             ,
        ///         >);
        /// // After:
        ///     System.Tuple<
        ///         int,
        ///         long
        ///     >
        ///         value;
        ///     System.Type type =
        ///         typeof(System.Tuple<,>);
        /// ]]></code></example>
        internal (TypeArgumentListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.ContainsDiagnostics)
            {
                return (node, false);
            }

            uint indentCount = indentationWalker.GetIndentCount(node);

            if (node.IsOmittedOnly())
            {
                return node.ReformatOmitted(options, indentCount, newLine, cancellationToken);
            }

            (TypeArgumentListSyntax result, bool normalized) =
                node.Reformat(options, indentCount, false, newLine, cancellationToken);

            bool widthChanged = false;

            if (!result.IsMultiline(cancellationToken)
                && node.WillChopForWidth(result, options, indentationWalker)
            )
            {
                (result, widthChanged) =
                    result.Reformat(options, indentCount, true, newLine, cancellationToken);
            }

            return (result, normalized || widthChanged);
        }

        /// <summary>
        /// Predicts whether this list will be multiline after its own formatting at its current position.
        /// An ordinary list already spanning lines stays multiline, and a compact one chops when its line is too
        /// long. An omitted-only list stays multiline only when protective trivia blocks its collapse. Read-only.
        /// </summary>
        /// <example>At default width:
        /// <code><![CDATA[
        /// Tuple<
        ///     ,
        /// >              // false: the omitted list collapses
        /// Tuple<int>     // false
        /// Tuple<int
        /// >              // true
        /// ]]></code></example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            if (!node.IsMultiline(cancellationToken))
            {
                return !node.IsOmittedOnly() && node.WillChopForWidth(node, options, indentationWalker);
            }

            return !node.IsOmittedOnly() || !node.HasWhitespaceOnlyInterior();
        }

        /// <summary>
        /// Decides width chopping of a compact ordinary list: the candidate's current line, measured in the list's
        /// parent context up to a predicted argument opener, exceeds the maximum length. Equality fits.
        /// </summary>
        /// <example>At max_line_length = 36, <c>J&lt;string&gt;("first", "second");</c> at level 2 returns false
        /// (the arguments chop first); <c>System.Tuple.Create&lt;int, string&gt;(1, "a");</c> returns true.</example>
        private bool WillChopForWidth(
            TypeArgumentListSyntax candidate,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker
        ) =>
            candidate.Arguments.Count > 0
            && indentationWalker.IsMaxLineLengthExceededBeforePredictedArgumentBreak(node, candidate, options);

        /// <summary>
        /// Normalizes entry, comma and closer boundaries at the supplied opener baseline, with optional chopping.
        /// Whitespace-only entry/comma breaks join first; the authored multiline shape is captured beforehand so
        /// joining never removes the list's only break. Entry interiors and opener placement are unchanged.
        /// </summary>
        /// <example>At opener level 1 with four spaces:
        /// <code><![CDATA[
        /// // Before:
        ///     System.Tuple<int
        ///     , long> value;
        /// // After:
        ///     System.Tuple<
        ///         int,
        ///         long
        ///     > value;
        /// ]]></code></example>
        private (TypeArgumentListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint indentCount,
            bool expandForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool expanded = node.IsMultiline(cancellationToken) || expandForWidth;

            (TypeArgumentListSyntax result, bool joined) = node.JoinCommaBoundaries(cancellationToken);

            (result, bool normalized) =
                result.ReformatSeparatedListBoundaries(
                    result.LessThanToken,
                    result.Arguments.GetWithSeparators(),
                    result.GreaterThanToken,
                    options,
                    indentCount,
                    expanded,
                    newLine,
                    cancellationToken
                );

            return (result, joined || normalized);
        }

        /// <summary>
        /// Joins whitespace-only entry/comma boundaries without a separator. Protective trivia keeps a comma
        /// separate; entry interiors are untouched.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// // Before:
        /// Tuple<int
        ///     , long>
        /// // After this operation only:
        /// Tuple<int, long>
        /// // Before and after (unchanged: the comment protects the comma):
        /// Tuple<int // keep
        ///     , long>
        /// ]]></code></example>
        private (TypeArgumentListSyntax Node, bool Changed) JoinCommaBoundaries(CancellationToken cancellationToken)
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            for (int index = 0; index < node.Arguments.SeparatorCount; index++)
            {
                SyntaxToken previous = node.Arguments[index].GetLastToken();
                SyntaxToken comma = node.Arguments.GetSeparator(index);

                (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                    previous.JoinWhitespaceOnlyBoundary(comma, default, cancellationToken);

                if (changed)
                {
                    replacements[previous] = previous.WithTrailingTrivia(trailing);
                    replacements[comma] = comma.WithLeadingTrivia(leading);
                }
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
        }

        /// <summary>
        /// Formats an omitted-only list, preserving arity. A multiline interior containing only whitespace and line
        /// breaks collapses, joining separated boundaries with no space and keeping already-inline spacing. Any
        /// protective trivia keeps the whole interior: each comma on its own line at baseline + 1 and the closer at
        /// baseline, with gaps removed and standalone comments at baseline + 1. Compact lists are unchanged.
        /// </summary>
        /// <example>At opener level 2:
        /// <code><![CDATA[
        /// // Before:
        ///         typeof(System.Tuple<
        ///             ,
        ///         >)
        ///         typeof(System.Tuple<, // slot
        /// ,>)
        /// // After:
        ///         typeof(System.Tuple<,>)
        ///         typeof(System.Tuple<
        ///             , // slot
        ///             ,
        ///         >)
        /// ]]></code></example>
        private (TypeArgumentListSyntax Node, bool Changed) ReformatOmitted(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (!node.IsMultiline(cancellationToken))
            {
                return (node, false);
            }

            List<SyntaxToken> tokens = [node.LessThanToken, .. node.Arguments.GetSeparators(), node.GreaterThanToken];
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];
            bool collapse = node.HasWhitespaceOnlyInterior();

            for (int index = 1; index < tokens.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                SyntaxToken preceding = tokens[index - 1];
                SyntaxToken following = tokens[index];
                SyntaxTriviaList trailing;
                SyntaxTriviaList leading;
                bool trailingChanged;
                bool leadingChanged;

                if (collapse)
                {
                    (trailing, leading, bool joined) =
                        preceding.JoinWhitespaceOnlyBoundary(following, default, cancellationToken);

                    trailingChanged = joined;
                    leadingChanged = joined;
                }
                else
                {
                    uint indentation =
                        following.IsKind(SyntaxKind.GreaterThanToken)
                            ? indentCount
                            : indentCount + 1;

                    (trailing, trailingChanged, leading, leadingChanged) =
                        preceding.ReformatBoundaryTrivia(
                            following,
                            BoundaryLayout.Attached(indentCount: indentation, breakRequired: true)
                                .WithCommentIndent(indentCount + 1),
                            options,
                            newLine,
                            cancellationToken
                        );
                }

                if (trailingChanged)
                {
                    SyntaxToken current = replacements.TryGetValue(preceding, out SyntaxToken replacement) ? replacement : preceding;
                    replacements[preceding] = current.WithTrailingTrivia(trailing);
                }

                if (leadingChanged)
                {
                    SyntaxToken current = replacements.TryGetValue(following, out SyntaxToken replacement) ? replacement : following;
                    replacements[following] = current.WithLeadingTrivia(leading);
                }
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
        }

        private bool IsOmittedOnly() =>
            node.Arguments.All(static argument => argument is OmittedTypeArgumentSyntax);

        /// <summary>Whether every trivia between the delimiters is whitespace or a line break.</summary>
        private bool HasWhitespaceOnlyInterior() =>
            node.LessThanToken.TrailingTrivia
                .Concat(
                    node.DescendantTokens()
                        .Where(token => token != node.LessThanToken && token != node.GreaterThanToken)
                        .SelectMany(token => token.LeadingTrivia.Concat(token.TrailingTrivia))
                )
                .Concat(node.GreaterThanToken.LeadingTrivia)
                .All(
                    static trivia =>
                        trivia.Kind()
                            is SyntaxKind.WhitespaceTrivia
                            or SyntaxKind.EndOfLineTrivia
                );

        private bool IsMultiline(CancellationToken cancellationToken) =>
            !node.LessThanToken.Span.ConnectsOnTheSameLineWith(
                node.GreaterThanToken.Span,
                node.SyntaxTree,
                cancellationToken
            );
    }
}
