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
        /// <summary>Identifies an omitted-only interior whose complete boundary trivia permits collapse.</summary>
        /// <example><c>&lt; , &gt;</c> returns true; <c>&lt; /* guard */ , &gt;</c> and <c>&lt;int&gt;</c> return false.</example>
        internal bool HasUnprotectedOmittedInterior() =>
            node.Arguments.All(static argument => argument is OmittedTypeArgumentSyntax)
            && node.LessThanToken.TrailingTrivia.Concat(node.GreaterThanToken.LeadingTrivia)
                .Concat(
                    node.Arguments
                        .GetWithSeparators()
                        .SelectMany(
                            static part => 
                                part.GetLeadingTrivia()
                                    .Concat(
                                        part.GetTrailingTrivia()
                                    )
                        )
                )
                .All(static trivia => trivia.Kind() is SyntaxKind.WhitespaceTrivia or SyntaxKind.EndOfLineTrivia);

        /// <summary>
        /// Normalizes direct entry, comma, and closer boundaries at the supplied opener baseline.
        /// Chops physical multiline ordinary lists or a caller-requested width fallback.
        /// Preserves opener placement, exterior trivia, standalone commas, and complete type interiors.
        /// </summary>
        /// <remarks>
        /// Omitted-only interiors collapse only when wholly whitespace-only; protective trivia guards
        /// the complete interior. Protected multiline omitted lists place commas at B + 1 and the
        /// closer at B, without phantom entry lines. Width never expands an omitted-only list.
        /// </remarks>
        /// <example>
        /// With default options and indentCount = 1, applying only list-owned boundaries:
        /// <code><![CDATA[
        /// // Before:
        /// class C
        /// {
        ///     System.Tuple<int,
        /// string> value;
        /// }
        /// // After:
        /// class C
        /// {
        ///     System.Tuple<
        ///         int,
        ///         string
        ///     > value;
        /// }
        /// ]]></code>
        /// </example>
        /// <example>
        /// With the same options and baseline, omitted-only collapse preserves arity:
        /// <code><![CDATA[
        /// // Before:
        /// class C
        /// {
        ///     System.Type type = typeof(System.Tuple<
        ///         ,
        ///     >);
        /// }
        /// // After (Changed = true):
        /// class C
        /// {
        ///     System.Type type = typeof(System.Tuple<,>);
        /// }
        /// // Before and After (Changed = false; the comment guards the whole interior):
        /// class C
        /// {
        ///     System.Type type = typeof(System.Tuple< /* slots */ ,>);
        /// }
        /// ]]></code>
        /// </example>
        internal (TypeArgumentListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint indentCount,
            bool expandForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool omittedOnly = node.Arguments.All(static argument => argument is OmittedTypeArgumentSyntax);
            bool collapse = node.HasUnprotectedOmittedInterior();

            bool expanded =
                !collapse
                && (
                    (!omittedOnly && expandForWidth)
                    || !node.LessThanToken.Span.ConnectsOnTheSameLineWith(node.GreaterThanToken.Span, node.SyntaxTree, cancellationToken)
                );

            Dictionary<SyntaxToken, SyntaxToken> replacements = [];
            SyntaxToken previous = node.LessThanToken;

            // Read original positions and merge both edges of single-token entries.
            foreach (SyntaxNodeOrToken part in node.Arguments.GetWithSeparators())
            {
                cancellationToken.ThrowIfCancellationRequested();
                // Valid omitted entries have no content; only punctuation establishes their boundaries.
                if (omittedOnly && part.IsNode)
                {
                    continue;
                }

                NormalizeBoundary(previous, part, indentCount + 1, expanded && (omittedOnly || part.IsNode));
                previous = part.IsNode ? part.AsNode()!.GetLastToken() : part.AsToken();
            }

            NormalizeBoundary(previous, node.GreaterThanToken, indentCount, expanded);

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);

            // Collect only boundary edges, leaving delegated type interiors untouched.
            // Before: Tuple<int, string>. After this required boundary at level 2:
            // Tuple<int,
            //         string>
            void NormalizeBoundary(SyntaxToken preceding, SyntaxNodeOrToken following, uint indentation, bool required)
            {
                SyntaxTriviaList trailing;
                SyntaxTriviaList leading;
                bool trailingChanged;
                bool leadingChanged;
                if (collapse)
                {
                    (trailing, leading, bool joined) = preceding.JoinWhitespaceOnlyBoundary(following, default, cancellationToken);
                    trailingChanged = joined;
                    leadingChanged = joined;
                }
                else
                {
                    (trailing, trailingChanged, leading, leadingChanged) =
                        preceding.ReformatBoundaryTrivia(
                            following,
                            BoundaryLayout.Attached(indentation, required),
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
                    SyntaxToken first = following.IsNode ? following.AsNode()!.GetFirstToken() : following.AsToken();
                    SyntaxToken current = replacements.TryGetValue(first, out SyntaxToken replacement) ? replacement : first;
                    replacements[first] = current.WithLeadingTrivia(leading);
                }
            }
        }
    }
}
