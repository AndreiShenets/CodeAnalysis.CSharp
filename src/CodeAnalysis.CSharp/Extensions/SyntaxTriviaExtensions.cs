using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SyntaxTriviaExtensions
{
    /// <summary>
    /// Ensures caller-required blank-line separation at an already broken entry boundary.
    /// Leading comment groups stay with the following entry; their internal gaps do not satisfy separation.
    /// Directives partition active trivia into independently separated groups. Directive bytes, disabled
    /// text, adjacent directive sequences, comment text and larger authored gaps are preserved.
    /// Only inserts EOL trivia; returns both sides for the caller to apply to its owned boundary.
    /// </summary>
    /// <example>
    /// Applied to the A/B and B/C boundaries:
    /// <code>
    /// // Before:
    /// class A { }
    /// #region Types
    /// // B's comment.
    /// class B { }
    /// #endregion
    /// class C { }
    /// // After:
    /// class A { }
    ///
    /// #region Types
    ///
    /// // B's comment.
    /// class B { }
    ///
    /// #endregion
    ///
    /// class C { }
    /// </code>
    /// Already separated groups remain unchanged. Disabled text between #else and #endif stays exact.
    /// </example>
    internal static (SyntaxTriviaList Trailing, SyntaxTriviaList Leading) EnsureBoundaryBlankLines(
        this SyntaxToken previous,
        SyntaxToken following,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    )
    {
        SyntaxTriviaList trailing = previous.TrailingTrivia;
        SyntaxTriviaList leading = following.LeadingTrivia;

        if (previous.IsFrozenGap(following))
        {
            return (trailing, leading);
        }

        int boundaryCount = trailing.Count + leading.Count;
        List<int> insertions = [];
        bool gapRequired = true;
        bool afterProtectedTrivia = false;
        int runStart = 0;
        int firstBreak = -1;
        int breaks = 0;

        for (int index = 0; index <= boundaryCount; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            SyntaxTrivia trivia =
                index < boundaryCount ? GetBoundaryTrivia(trailing, leading, index) : default;

            if (trivia.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                continue;
            }

            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                firstBreak = firstBreak < 0 ? index : firstBreak;
                breaks++;
                continue;
            }

            bool protectedContinuation =
                trivia.IsKind(SyntaxKind.DisabledTextTrivia)
                || (afterProtectedTrivia && trivia.IsDirective);

            if (gapRequired && breaks > 0 && !protectedContinuation)
            {
                if (breaks < 2)
                {
                    insertions.Add(firstBreak >= 0 ? firstBreak + 1 : runStart);
                }

                gapRequired = false;
            }

            // A directive already contains its terminating EOL. Disabled text is opaque;
            // wait for the next directive before resuming active-boundary separation.
            if (trivia.IsDirective)
            {
                gapRequired = true;
            }
            else if (trivia.IsKind(SyntaxKind.DisabledTextTrivia))
            {
                gapRequired = false;
            }

            afterProtectedTrivia = trivia.IsDirective || trivia.IsKind(SyntaxKind.DisabledTextTrivia);
            breaks = trivia.IsDirective ? 1 : 0;
            firstBreak = -1;
            runStart = index + 1;
        }

        // Apply right to left so all insertion positions refer to the original boundary snapshot.
        for (int index = insertions.Count - 1; index >= 0; index--)
        {
            int position = insertions[index];

            // An inserted break next to a bare CR or LF would read back as one CRLF and lose the gap, so the
            // adjacent break takes the supplied ending too, including a directive's own final break.
            if (position > 0
                && JoinsIntoOneBreak(GetBoundaryTrivia(trailing, leading, position - 1), newLine)
            )
            {
                (trailing, leading) =
                    ReplaceBoundaryTrivia(
                        trailing,
                        leading,
                        position - 1,
                        GetBoundaryTrivia(trailing, leading, position - 1).WithFinalBreak(newLine)
                    );
            }

            if (position < trailing.Count + leading.Count
                && JoinsIntoOneBreak(newLine, GetBoundaryTrivia(trailing, leading, position))
            )
            {
                (trailing, leading) = ReplaceBoundaryTrivia(trailing, leading, position, newLine);
            }

            if (position <= previous.TrailingTrivia.Count)
            {
                trailing = trailing.Insert(position, newLine);
            }
            else
            {
                leading = leading.Insert(position - previous.TrailingTrivia.Count, newLine);
            }
        }

        return (trailing, leading);
    }

    /// <summary>
    /// Checks whether two adjacent line breaks read back as a single CRLF: a bare CR, or a directive ending with
    /// one, followed by a bare LF. Each end-of-line trivia holds exactly one break, so comparing with Roslyn's
    /// break trivia needs no text.
    /// </summary>
    /// <example>CR then LF and <c>#region R</c> + CR then LF are true; CRLF then LF and LF then CR are
    /// false.</example>
    private static bool JoinsIntoOneBreak(SyntaxTrivia first, SyntaxTrivia second) =>
        first.EndsWithBareCarriageReturn() && second.IsEquivalentTo(SyntaxFactory.LineFeed);

    /// <summary>
    /// Separates each adjacent pair from <paramref name="start"/> on that would read back as one CRLF: under a CR
    /// ending the LF takes it, otherwise the bare CR, a directive's own final break included, takes the ending.
    /// </summary>
    /// <example>With LF, <c>#pragma warning restore ASCA0001</c> + CR, then LF becomes the directive + LF, then
    /// LF. With CR, CR then LF becomes CR then CR.</example>
    private static (SyntaxTriviaList TriviaList, bool Changed) SeparateJoiningBreaks(
        SyntaxTriviaList triviaList,
        int start,
        SyntaxTrivia newLine
    )
    {
        List<SyntaxTrivia> result = [.. triviaList];
        bool changed = false;
        bool carriageReturnEnding = newLine.IsEquivalentTo(SyntaxFactory.CarriageReturn);

        for (int index = Math.Max(0, start); index + 1 < result.Count; index++)
        {
            if (!JoinsIntoOneBreak(result[index], result[index + 1]))
            {
                continue;
            }

            if (carriageReturnEnding)
            {
                result[index + 1] = newLine;
            }
            else
            {
                result[index] = result[index].WithFinalBreak(newLine);
            }

            changed = true;
        }

        return changed ? (SyntaxFactory.TriviaList(result), true) : (triviaList, false);
    }

    extension(SyntaxTrivia trivia)
    {
        /// <summary>
        /// Tests whether this trivia's final line break is a bare CR: a CR end-of-line trivia, or a directive whose
        /// own line ends with one.
        /// </summary>
        /// <example>CR and <c>#nullable enable</c> + CR: true. CRLF, LF and <c>#nullable enable</c> + LF:
        /// false.</example>
        private bool EndsWithBareCarriageReturn() =>
            trivia.IsEquivalentTo(SyntaxFactory.CarriageReturn)
            || (
                trivia.GetStructure() is DirectiveTriviaSyntax directive
                && directive.EndOfDirectiveToken.TrailingTrivia.LastOrDefault().IsEquivalentTo(SyntaxFactory.CarriageReturn)
            )
            || trivia.GetFinalDocumentationBreak() is { Text: "\r" };

        /// <summary>
        /// Returns the line break that ends a single-line documentation comment, which Roslyn keeps inside the
        /// comment's structure, or <see langword="null"/> for other trivia.
        /// </summary>
        /// <example><c>/// &lt;summary&gt;A&lt;/summary&gt;</c> + CR: the CR token. A <c>/** */</c> comment, a
        /// line comment or an end-of-line trivia: <see langword="null"/>.</example>
        private SyntaxToken? GetFinalDocumentationBreak() =>
            trivia.GetStructure() is DocumentationCommentTriviaSyntax comment
            && comment.Content.LastOrDefault()?.GetLastToken() is
            {
                RawKind: (int)SyntaxKind.XmlTextLiteralNewLineToken
            } finalBreak
            && finalBreak.Span.End == comment.EndOfComment.SpanStart
                ? finalBreak
                : null;

        /// <summary>
        /// Returns this trivia with its final line break replaced by <paramref name="newLine"/>: an end-of-line
        /// trivia becomes it, and a directive or single-line documentation comment keeps its text with its own
        /// line ending replaced. Other trivia is returned unchanged.
        /// </summary>
        /// <example>With LF: CR becomes LF; <c>#region R</c> + CR becomes <c>#region R</c> + LF;
        /// <c>/// &lt;summary&gt;A&lt;/summary&gt;</c> + CR ends with LF.</example>
        private SyntaxTrivia WithFinalBreak(SyntaxTrivia newLine)
        {
            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                return newLine;
            }

            if (trivia.GetFinalDocumentationBreak() is { } documentationBreak
                && trivia.GetStructure() is DocumentationCommentTriviaSyntax comment
            )
            {
                string text = newLine.ToFullString();

                return SyntaxFactory.Trivia(
                    comment.ReplaceToken(
                        documentationBreak,
                        SyntaxFactory.Token(
                            documentationBreak.LeadingTrivia,
                            SyntaxKind.XmlTextLiteralNewLineToken,
                            text,
                            text,
                            documentationBreak.TrailingTrivia
                        )
                    )
                );
            }

            if (trivia.GetStructure() is not DirectiveTriviaSyntax directive
                || directive.EndOfDirectiveToken.TrailingTrivia.LastOrDefault() is not
                {
                    RawKind: (int)SyntaxKind.EndOfLineTrivia
                } finalBreak
            )
            {
                return trivia;
            }

            SyntaxToken end = directive.EndOfDirectiveToken;

            return SyntaxFactory.Trivia(
                directive.ReplaceToken(end, end.WithTrailingTrivia(end.TrailingTrivia.Replace(finalBreak, newLine)))
            );
        }
    }

    /// <summary>
    /// Replaces the trivia at a combined boundary index: trailing trivia of the previous token first, then
    /// leading trivia of the following token.
    /// </summary>
    private static (SyntaxTriviaList Trailing, SyntaxTriviaList Leading) ReplaceBoundaryTrivia(
        SyntaxTriviaList trailing,
        SyntaxTriviaList leading,
        int index,
        SyntaxTrivia replacement
    ) =>
        index < trailing.Count
            ? (trailing.RemoveAt(index).Insert(index, replacement), leading)
            : (trailing, leading.RemoveAt(index - trailing.Count).Insert(index - trailing.Count, replacement));

    extension(SyntaxTriviaList triviaList)
    {
        /// <summary>
        /// Normalizes direct end-of-line trivia in a caller-owned list. Structured trivia,
        /// comment interiors, disabled text, and the number of line breaks are preserved.
        /// </summary>
        /// <example>
        /// With <c>newLine = SyntaxFactory.LineFeed</c>; escapes identify exact EOL bytes:
        /// <code>
        /// // Before: whitespace("    "), EndOfLine("\r\n"), comment("/* a\r\nb */")
        /// // After:  whitespace("    "), EndOfLine("\n"),   comment("/* a\r\nb */")
        /// // Changed = true. The newline inside the comment is not a direct EOL trivia and stays unchanged.
        /// </code>
        /// </example>
        internal (SyntaxTriviaList TriviaList, bool Changed) NormalizeEndOfLineTrivia(SyntaxTrivia newLine)
        {
            if (!newLine.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                throw new ArgumentException("Expected end-of-line trivia.", nameof(newLine));
            }

            List<SyntaxTrivia>? result = null;
            string lineEnding = newLine.ToFullString();
            bool changed = false;

            for (int index = 0; index < triviaList.Count; index++)
            {
                SyntaxTrivia trivia = triviaList[index];
                if (trivia.IsKind(SyntaxKind.EndOfLineTrivia) && trivia.ToFullString() != lineEnding)
                {
                    result ??= triviaList.ToList();
                    result[index] = newLine;
                    changed = true;
                }
            }

            if (!changed)
            {
                return (triviaList, false);
            }

            return (result is null ? triviaList : SyntaxFactory.TriviaList(result), changed);
        }

        /// <summary>
        /// Removes final whitespace trivia and appends a line break unless the remaining list already ends with one.
        /// An existing final EOL retains its spelling; comment contents are not trimmed.
        /// </summary>
        /// <example>
        /// With <c>newLine = SyntaxFactory.LineFeed</c>; each quoted item is one trivia:
        /// <code>
        /// // Before: comment("/* note */"), whitespace("  ")
        /// // After:  comment("/* note */"), EndOfLine("\n"); changed = true.
        /// // Before: comment("/* note */"), EndOfLine("\r\n")
        /// // After:  unchanged; changed = false, even though newLine is LF.
        /// </code>
        /// </example>
        internal SyntaxTriviaList EnsureEndsWithEndOfLineTrivia(SyntaxTrivia newLine, out bool changed)
        {
            changed = false;

            while (triviaList.Count > 0 && triviaList[triviaList.Count - 1].IsKind(SyntaxKind.WhitespaceTrivia))
            {
                triviaList = triviaList.RemoveAt(triviaList.Count - 1);
                changed = true;
            }

            if (triviaList.Count > 0)
            {
                SyntaxTrivia lastTrivia = triviaList[triviaList.Count - 1];

                if (lastTrivia.IsKind(SyntaxKind.EndOfLineTrivia))
                {
                    return triviaList;
                }
            }

            changed = true;
            return SyntaxFactory.TriviaList(triviaList.Append(newLine));
        }
    }

    extension<TNode>(TNode node) where TNode : SyntaxNode
    {
        /// <summary>
        /// Normalizes caller-owned adjacent component boundaries and applies both trivia sides,
        /// leaving component interiors and exterior trivia unchanged.
        /// </summary>
        /// <remarks>
        /// Components must be adjacent, in source order, and belong to the supplied node snapshot.
        /// A default first token represents the file-leading boundary; no preceding trivia is then changed.
        /// The caller selects owned boundaries and their layout; this helper performs no joining or traversal.
        /// All scans use the original snapshot, merging edits to tokens shared by two boundaries.
        /// Shared boundary normalization preserves comment order, directive formatting/EOLs and disabled text.
        /// </remarks>
        /// <example>
        /// With components [public, static, void], four-space indentation and
        /// <c>BoundaryLayout.Structural(indentCount: 2, breakRequired: false)</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public
        ///
        /// static
        ///
        /// void M() { }
        /// }
        /// // After (Changed = true; both sides of static receive edits):
        /// class C
        /// {
        ///     public
        ///         static
        ///         void M() { }
        /// }
        /// </code>
        /// Inline <c>public static void M() { }</c> is unchanged (<c>Changed = false</c>).
        /// </example>
        internal (TNode Node, bool Changed) ReformatBoundaries(
            IReadOnlyList<SyntaxNodeOrToken> components,
            BoundaryLayout layout,
            FormattingOptions options,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            for (int index = 1; index < components.Count; index++)
            {
                CollectBoundaryReplacements(
                    components[index - 1],
                    components[index],
                    replacements,
                    layout,
                    options,
                    newLine,
                    cancellationToken
                );
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
        }

        /// <summary>
        /// Normalizes adjacent node-list boundaries without materializing a node-or-token collection.
        /// Uses the same snapshot, ownership and trivia rules as the mixed-component overload.
        /// </summary>
        internal (TNode Node, bool Changed) ReformatBoundaries<TMember>(
            SyntaxList<TMember> components,
            BoundaryLayout layout,
            FormattingOptions options,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) where TMember : SyntaxNode
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            for (int index = 1; index < components.Count; index++)
            {
                CollectBoundaryReplacements(
                    components[index - 1],
                    components[index],
                    replacements,
                    layout,
                    options,
                    newLine,
                    cancellationToken
                );
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
        }

        /// <summary>
        /// Normalizes adjacent nodes from a sequence without materializing a node-or-token collection.
        /// Enumerates the original snapshot once and applies the collected replacements afterward.
        /// </summary>
        internal (TNode Node, bool Changed) ReformatBoundaries(
            IEnumerable<SyntaxNode> components,
            BoundaryLayout layout,
            FormattingOptions options,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            using IEnumerator<SyntaxNode> enumerator = components.GetEnumerator();

            if (!enumerator.MoveNext())
            {
                return (node, false);
            }

            Dictionary<SyntaxToken, SyntaxToken> replacements = [];
            SyntaxNode previous = enumerator.Current;

            while (enumerator.MoveNext())
            {
                SyntaxNode following = enumerator.Current;

                CollectBoundaryReplacements(
                    previous,
                    following,
                    replacements,
                    layout,
                    options,
                    newLine,
                    cancellationToken
                );

                previous = following;
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
        }

        /// <summary>
        /// Normalizes the internal boundaries of a caller-selected separated list using its opener's structural baseline.
        /// Collects both trivia sides against one snapshot, merging edits to tokens shared by adjacent boundaries.
        /// </summary>
        /// <remarks>
        /// The caller supplies a valid node, its opener and closer, and its direct entries/separators from that same
        /// snapshot. The caller owns host eligibility and the expansion decision. Entries use baseline +1 and the
        /// closer uses baseline; standalone interior comments use baseline +1 even before the closer.
        /// Expansion requests breaks before entries and the closer, not before separators.
        /// Preserves opener placement, exterior trivia, entry interiors, inline spacing and authored standalone commas.
        /// Shared boundary normalization preserves comments, directive formatting/EOLs and disabled text; no joining
        /// or descendant traversal occurs here.
        /// </remarks>
        /// <example>
        /// For M's parameter list, with indentCount = 1, expanded = true and four-space indentation:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M(int first,
        /// int second) { }
        /// }
        /// // After (list boundaries only):
        /// class C
        /// {
        ///     void M(
        ///         int first,
        ///         int second
        ///     ) { }
        /// }
        /// </code>
        /// A comment-protected standalone comma keeps its code-line boundary:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M(
        ///         int first // explanation
        ///         ,
        ///         int second
        ///     ) { }
        /// }
        /// // After (unchanged, Changed = false):
        /// class C
        /// {
        ///     void M(
        ///         int first // explanation
        ///         ,
        ///         int second
        ///     ) { }
        /// }
        /// </code>
        /// </example>
        internal (TNode Node, bool Changed) ReformatSeparatedListBoundaries(
            SyntaxToken opener,
            SyntaxNodeOrTokenList entriesAndSeparators,
            SyntaxToken closer,
            FormattingOptions options,
            uint indentCount,
            bool expanded,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];
            SyntaxToken previous = opener;

            foreach (SyntaxNodeOrToken child in entriesAndSeparators)
            {
                cancellationToken.ThrowIfCancellationRequested();
                NormalizeBoundary(previous, child, indentCount + 1, expanded && child.IsNode);
                previous = child.IsNode ? child.AsNode()!.GetLastToken() : child.AsToken();
            }

            NormalizeBoundary(previous, closer, indentCount, expanded);

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);

            // <summary>
            // Collects edits to the preceding token's trailing trivia and following part's leading trivia.
            // Merges both sides into captured replacements without changing the snapshot used by later scans
            // or rewriting entry interiors. Shared normalization preserves comments, directives and disabled text.
            // </summary>
            // <example>
            // For the comma / second parameter only, with required = true, indentation = 2 and four-space indentation:
            // <code>
            // // Before:
            // class C
            // {
            //     void M(int first, int second) { }
            // }
            // // After applying collected replacements:
            // class C
            // {
            //     void M(int first,
            //         int second) { }
            // }
            // </code>
            // </example>
            void NormalizeBoundary(SyntaxToken preceding, SyntaxNodeOrToken following, uint indentation, bool required)
            {
                (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                    preceding.ReformatBoundaryTrivia(
                        following,
                        BoundaryLayout.Attached(indentCount: indentation, breakRequired: required)
                            .WithCommentIndent(indentCount + 1),
                        options,
                        newLine,
                        cancellationToken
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

    /// <summary>
    /// Collects edits for one original-snapshot boundary, merging with edits from adjacent boundaries.
    /// For a single-token middle component, its leading and trailing replacements both survive.
    /// </summary>
    private static void CollectBoundaryReplacements(
        SyntaxNodeOrToken previous,
        SyntaxNodeOrToken following,
        Dictionary<SyntaxToken, SyntaxToken> replacements,
        BoundaryLayout layout,
        FormattingOptions options,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    )
    {
        SyntaxToken previousToken = previous.IsToken ? previous.AsToken() : previous.AsNode()!.GetLastToken();
        SyntaxToken followingToken = following.IsToken ? following.AsToken() : following.AsNode()!.GetFirstToken();

        (SyntaxTriviaList trailingTrivia, bool trailingChanged, SyntaxTriviaList leadingTrivia, bool leadingChanged) =
            previousToken.ReformatBoundaryTrivia(following, layout, options, newLine, cancellationToken);

        // A single-token component can receive leading and trailing edits from different boundaries.
        if (trailingChanged)
        {
            SyntaxToken replacement =
                replacements.TryGetValue(previousToken, out SyntaxToken existing) ? existing : previousToken;

            replacements[previousToken] = replacement.WithTrailingTrivia(trailingTrivia);
        }

        if (leadingChanged)
        {
            SyntaxToken replacement =
                replacements.TryGetValue(followingToken, out SyntaxToken existing) ? existing : followingToken;

            replacements[followingToken] = replacement.WithLeadingTrivia(leadingTrivia);
        }
    }

    extension(SyntaxNode node)
    {
        /// <summary>
        /// Reindents a node's leading comments and first code token to the same configured level.
        /// Returns trivia for the caller to apply to the node; descendant indentation is preserved.
        /// </summary>
        /// <example>
        /// For this top-level return statement, with space indentation and indentCount 0:
        /// <code>
        /// // Before:
        ///     // Finished.
        ///     return;
        /// // After applying the returned leading trivia (Changed = true):
        /// // Finished.
        /// return;
        /// </code>
        /// </example>
        internal (SyntaxTriviaList TrivialList, bool Changed) ReformatLeadingTrivia(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.AsSyntaxNodeOrToken().ReformatLeadingTrivia(options, indentCount, newLine, cancellationToken);

        /// <summary>
        /// Reindents a node's leading comments at indentCount and its first code token at lastIndentCount.
        /// Returns only leading trivia, allowing the caller to place comments separately without shifting the node's interior.
        /// </summary>
        /// <example>
        /// For M's block node, with four-space indentation, indentCount 2, and lastIndentCount 1:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M()
        /// // Body.
        /// { }
        /// }
        /// // After applying the returned leading trivia (Changed = true):
        /// class C
        /// {
        ///     void M()
        ///         // Body.
        ///     { }
        /// }
        /// </code>
        /// </example>
        internal (SyntaxTriviaList TrivialList, bool Changed) ReformatLeadingTrivia(
            FormattingOptions options,
            uint indentCount,
            uint lastIndentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    options,
                    indentCount,
                    lastIndentCount,
                    newLine,
                    cancellationToken
                );
    }

    extension(SyntaxToken token)
    {
        /// <summary>
        /// Joins a separated whitespace-only boundary with the caller-selected separator.
        /// The caller owns eligibility and both edges; inline spacing and protective trivia stay exact.
        /// </summary>
        /// <remarks>Both adjacent parts must belong to the same syntax snapshot.</remarks>
        /// <example>With a one-space separator and an eligible leading arrow:
        /// <code>
        /// // Before:
        /// int M()
        ///     =&gt;
        ///
        ///         0;
        /// // After applying both results (Changed = true):
        /// int M()
        ///     =&gt; 0;
        /// // Before:
        /// int M()
        ///     =&gt; // explanation
        ///         0;
        /// // After (unchanged, Changed = false):
        /// int M()
        ///     =&gt; // explanation
        ///         0;
        /// </code></example>
        internal (SyntaxTriviaList Trailing, SyntaxTriviaList Leading, bool Changed) JoinWhitespaceOnlyBoundary(
            SyntaxNodeOrToken following,
            SyntaxTriviaList separator,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken first =
                following.IsNode
                    ? following.AsNode()!.GetFirstToken()
                    : following.AsToken();

            if (token.Span.ConnectsOnTheSameLineWith(first.Span, token.SyntaxTree!, cancellationToken)
                || token.IsFrozenGap(first)
                || !token.TrailingTrivia.Concat(first.LeadingTrivia)
                    .All(
                        static trivia =>
                            trivia.Kind()
                                is SyntaxKind.WhitespaceTrivia
                                or SyntaxKind.EndOfLineTrivia
                    )
            )
            {
                return (token.TrailingTrivia, first.LeadingTrivia, false);
            }

            return (separator, default(SyntaxTriviaList), true);
        }

        /// <summary>
        /// Normalizes the boundary before a following child, returning separate results for each owner.
        /// Comments keep their ownership; standalone comment indentation shifts as a unit.
        /// Directives and disabled text retain their contents and original side of the boundary.
        /// </summary>
        /// <remarks>
        /// Computes trailing and leading trivia for one boundary without replacing tokens or nodes.
        /// Callers apply each changed side according to ownership, including separately owned
        /// host/child boundaries.
        /// A default preceding token denotes the start of the file. Its following token supplies the
        /// syntax tree, and only leading trivia is returned; no initial line break is introduced.
        /// <para>
        /// <paramref name="layout"/> supplies the owner's target placement and named trivia contract,
        /// including statement grouping, protected directive partitions, and comment indentation.
        /// Changed flags compare the resulting trivia, including line-ending-only changes.
        /// When a bare CR terminator precedes a blank line normalized to LF, that CR takes the configured
        /// ending too; otherwise reparsing would consume the blank line as CRLF.
        /// </para>
        /// </remarks>
        /// <example>
        /// Boundary from the invocation's semicolon to <c>return</c>, with four-space indentation,
        /// <c>layout = BoundaryLayout.BetweenStatements(indentCount: 2)</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M()
        ///     {
        ///         System.Console.WriteLine(1); /* keep */ return;
        ///     }
        /// }
        /// // After applying both returned trivia lists:
        /// class C
        /// {
        ///     void M()
        ///     {
        ///         System.Console.WriteLine(1); /* keep */
        ///         return;
        ///     }
        /// }
        /// </code>
        /// </example>
        /// <example>At the file edge, with a default preceding token and Grouped(0, true):
        /// <code>
        /// // Before:
        ///     /* header */ using System;
        /// // After:
        /// /* header */
        /// using System;
        /// // Before and After (directive prefix and terminating EOL preserved):
        ///   #nullable enable
        /// using System;
        /// </code>
        /// With configured LF, <c>"#nullable enable\r\r\nusing System;"</c> becomes
        /// <c>"#nullable enable\n\nusing System;"</c>: the directive's own CR takes the ending too, so the
        /// pair cannot read back as one CRLF.
        /// An existing blank-line prefix in <c>"#nullable enable\r \t\r\nusing System;"</c>
        /// stays exact as <c>"#nullable enable\r \t\nusing System;"</c>.
        /// </example>
        internal (
            SyntaxTriviaList TrailingTrivia,
            bool TrailingChanged,
            SyntaxTriviaList LeadingTrivia,
            bool LeadingChanged
        ) ReformatBoundaryTrivia(
            SyntaxNodeOrToken following,
            BoundaryLayout layout,
            FormattingOptions options,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool fileStart = token.RawKind == 0;
            SyntaxTree syntaxTree = token.SyntaxTree ?? following.SyntaxTree ?? throw new InvalidOperationException();
            SourceText sourceText = syntaxTree.GetText(cancellationToken);

            SyntaxTriviaList trailingTrivia = token.TrailingTrivia;
            SyntaxTriviaList leadingTrivia = following.GetLeadingTrivia();

            SyntaxToken followingToken = following.IsNode ? following.AsNode()!.GetFirstToken() : following.AsToken();

            // A gap beside a frozen node or token stays as written, at the start of the file too.
            // When a pragma restore ends the disabled region inside the following token's leading trivia,
            // keep everything through that restore verbatim and format only the restored leading trivia after it.
            if (token.IsFrozenGap(followingToken))
            {
                // A configured line ending still applies to the active trivia on either side of the frozen region.
                bool configuredEnding = options.LineEnding != EndOfLine.Infer;

                (SyntaxTriviaList activeTrailing, bool trailingChanged) =
                    configuredEnding && !token.IsFrozenToken()
                        ? trailingTrivia.NormalizeEndOfLineTrivia(newLine)
                        : (trailingTrivia, false);

                int restoreIndex = leadingTrivia.GetLastPragmaRestoreIndex();

                if (!followingToken.IsFrozenToken() && restoreIndex >= 0)
                {
                    (SyntaxTriviaList restoredLeading, bool restoredChanged) =
                        following.ReformatLeadingTrivia(
                            options.GetIndentation(layout.CommentIndent),
                            options.GetIndentation(layout.CodeIndent),
                            options.IndentStyle,
                            options.IndentSize,
                            newLine,
                            cancellationToken
                        );

                    if (configuredEnding)
                    {
                        // Everything through the restore is kept verbatim, so the prefix keeps its trivia count.
                        (SyntaxTriviaList restoredTail, bool tailChanged) =
                            SyntaxFactory.TriviaList(restoredLeading.Skip(restoreIndex + 1))
                                .NormalizeEndOfLineTrivia(newLine);

                        restoredLeading =
                            SyntaxFactory.TriviaList(restoredLeading.Take(restoreIndex + 1).Concat(restoredTail));
                        restoredChanged |= tailChanged;
                    }

                    // The file end keeps the presence of a final newline, so no break is added before it.
                    if (!layout.HasFollowingCode
                        && leadingTrivia.Count > 0
                        && !leadingTrivia.Last().IsKind(SyntaxKind.EndOfLineTrivia)
                        && !leadingTrivia.Last().IsKind(SyntaxKind.WhitespaceTrivia)
                    )
                    {
                        int end = restoredLeading.Count;

                        while (end > restoreIndex + 1
                            && restoredLeading[end - 1].Kind()
                                is SyntaxKind.EndOfLineTrivia
                                or SyntaxKind.WhitespaceTrivia
                        )
                        {
                            end--;
                        }

                        restoredLeading = SyntaxFactory.TriviaList(restoredLeading.Take(end));
                        restoredChanged = restoredLeading.ToFullString() != leadingTrivia.ToFullString();
                    }

                    // A bare CR from the restore on, its own included, must not read back as one CRLF with the
                    // formatted break after it.
                    (restoredLeading, bool separated) =
                        SeparateJoiningBreaks(restoredLeading, restoreIndex, newLine);

                    return (activeTrailing, trailingChanged, restoredLeading, restoredChanged || separated);
                }

                // Active trivia before a disabling pragma takes the configured ending too, so it cannot read back
                // as one CRLF with the active trailing break before it.
                int disableIndex = leadingTrivia.GetFirstPragmaDisableIndex();

                if (configuredEnding && disableIndex > 0)
                {
                    (SyntaxTriviaList activePrefix, bool prefixChanged) =
                        SyntaxFactory.TriviaList(leadingTrivia.Take(disableIndex)).NormalizeEndOfLineTrivia(newLine);

                    return (
                        activeTrailing,
                        trailingChanged,
                        prefixChanged
                            ? SyntaxFactory.TriviaList(activePrefix.Concat(leadingTrivia.Skip(disableIndex)))
                            : leadingTrivia,
                        prefixChanged
                    );
                }

                return (activeTrailing, trailingChanged, leadingTrivia, false);
            }

            // Index the original lists directly: combining them into a new SyntaxTriviaList
            // would reparent the trivia, invalidating the spans used below.
            int boundaryCount = trailingTrivia.Count + leadingTrivia.Count;
            int firstDirective = -1;
            int lastDirective = -1;

            for (int index = 0; index < boundaryCount; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (GetBoundaryTrivia(trailingTrivia, leadingTrivia, index).IsDirective)
                {
                    firstDirective = firstDirective < 0 ? index : firstDirective;
                    lastDirective = index;
                }
            }

            string indentation = options.GetIndentation(layout.CodeIndent);
            string commentIndentation = options.GetIndentation(layout.CommentIndent);
            bool newLineRequired = layout.BreakRequired;
            List<SyntaxTrivia> trailingResult = [];
            List<SyntaxTrivia> leadingResult = [];
            List<(SyntaxTrivia Trivia, bool Leading)> horizontalWhitespace = [];
            List<(SyntaxTrivia Trivia, bool Leading)> whitespaceRun = [];
            bool leadingRegion = fileStart;
            // A pending break and an already-emitted break are different: directives/disabled text
            // may include their own terminating EOL, which must not be duplicated.
            bool lineBreak = false;
            SyntaxTrivia? boundaryLineEnding = null;
            bool atLineStart = fileStart;
            int commentIndentationDelta = 0;

            // Consume each whitespace/EOL run, then emit its required separator before the next
            // meaningful trivia. Structural gaps are distinct from lines inside comment contents.
            // The scan and later comparisons touch only this boundary's trivia, never the
            // following child's subtree. Separate owners can recompute against the current boundary.
            for (int index = 0; index < boundaryCount; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                SyntaxTrivia trivia = GetBoundaryTrivia(trailingTrivia, leadingTrivia, index);

                if (trivia.IsKind(SyntaxKind.WhitespaceTrivia))
                {
                    horizontalWhitespace.Add((trivia, index >= trailingTrivia.Count));
                    whitespaceRun.Add((trivia, index >= trailingTrivia.Count));
                    continue;
                }

                if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
                {
                    whitespaceRun.Add((trivia, index >= trailingTrivia.Count));
                    horizontalWhitespace.Clear();
                    // Preserve an existing break unless its ending is explicitly configured.
                    boundaryLineEnding ??= options.LineEnding == EndOfLine.Infer ? trivia : newLine;
                    lineBreak = true;
                    commentIndentationDelta = 0;
                    continue;
                }

                bool leadingComment =
                    (lineBreak || atLineStart)
                    && trivia.Kind()
                        is SyntaxKind.SingleLineCommentTrivia
                        or SyntaxKind.MultiLineCommentTrivia
                        or SyntaxKind.SingleLineDocumentationCommentTrivia
                        or SyntaxKind.MultiLineDocumentationCommentTrivia;

                if (leadingComment)
                {
                    commentIndentationDelta =
                        GetCommentIndentationDelta(trivia, commentIndentation, options.IndentSize, cancellationToken);

                }

                // Preserve ownership of meaningful trivia. Separators follow the side currently being
                // built; once leading trivia begins, subsequent separators belong to the child.
                List<SyntaxTrivia> separatorResult = leadingRegion ? leadingResult : trailingResult;
                List<SyntaxTrivia> triviaResult = index < trailingTrivia.Count ? trailingResult : leadingResult;

                if (lineBreak || leadingComment || trivia.IsDirective)
                {
                    if (!EmitPreservedBreaks(index) && !atLineStart)
                    {
                        separatorResult.Add(boundaryLineEnding ?? newLine);
                    }

                    if (trivia.IsDirective)
                    {
                        // A directive's prefix is separate trivia, but belongs to its protected line.
                        foreach ((SyntaxTrivia whitespace, bool leading) in horizontalWhitespace)
                        {
                            (leading ? leadingResult : trailingResult).Add(whitespace);
                        }
                    }
                    else if (!trivia.IsKind(SyntaxKind.DisabledTextTrivia) && commentIndentation.Length > 0)
                    {
                        triviaResult.Add(SyntaxFactory.Whitespace(commentIndentation));
                    }
                }
                else
                {
                    // Inline whitespace keeps its exact bytes and ownership; only a broken boundary
                    // replaces it with structural indentation. This also preserves absent spaces.
                    foreach ((SyntaxTrivia whitespace, bool leading) in horizontalWhitespace)
                    {
                        (leading ? leadingResult : trailingResult).Add(whitespace);
                    }
                }

                horizontalWhitespace.Clear();
                whitespaceRun.Clear();
                // Adjacent comments on the same line move together, including a comment beginning
                // on the final line of a preceding multiline comment. Trailing code comments use zero delta.
                // A documentation comment moves as one block: its continuation lines take the new indentation.
                triviaResult.Add(
                    trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
                        ? ReindentDocumentationLines(trivia, commentIndentation, cancellationToken)
                        : ReindentMultilineComment(
                            trivia,
                            commentIndentationDelta,
                            options.IndentStyle,
                            options.IndentSize,
                            cancellationToken
                        )
                );
                leadingRegion |= index >= trailingTrivia.Count;
                boundaryLineEnding = null;
                // Keep structured trivia and disabled text intact, including any embedded final EOL.
                // Their source-line position tells us whether the next separator already has a break.
                atLineStart =
                    trivia.IsDirective
                    || (trivia.Kind() is SyntaxKind.DisabledTextTrivia
                            or SyntaxKind.SingleLineDocumentationCommentTrivia
                            or SyntaxKind.MultiLineDocumentationCommentTrivia
                        && syntaxTree.GetLineSpan(trivia.FullSpan, cancellationToken).EndLinePosition.Character == 0);

                lineBreak = atLineStart || trivia.IsKind(SyntaxKind.SingleLineCommentTrivia);
                // A standalone or multiline comment puts the following code below it. This is kept
                // separate from lineBreak so adjacent comments sharing a line remain together.
                // Only an owner selecting Attached permits code on a trailing multiline comment's final line.
                // Standalone comments still require separation from the following token.
                newLineRequired |=
                    leadingComment
                    || ((layout.BreakAfterMultilineComment || !trivia.IsKind(SyntaxKind.MultiLineCommentTrivia))
                        && trivia.FullSpan.IsMultiline(syntaxTree, cancellationToken));
            }

            // Complete the boundary immediately before the child's first token. Indentation goes
            // into its leading trivia; no delimiter, statement, or other child interior is rewritten.
            List<SyntaxTrivia> finalSeparatorResult = leadingRegion ? leadingResult : trailingResult;

            if (!layout.HasFollowingCode)
            {
                // EOF owns no code prefix: retain the final whitespace run without adding a separator.
                // Its breaks still take a configured line ending, and so does a bare CR right before the first
                // of them, which would otherwise read back as one CRLF with it.
                if (options.LineEnding != EndOfLine.Infer
                    && whitespaceRun.Count > 0
                    && whitespaceRun[0].Trivia.IsKind(SyntaxKind.EndOfLineTrivia)
                )
                {
                    ReplaceFinalBareCarriageReturn(whitespaceRun[0].Leading ? leadingResult : trailingResult);
                }

                foreach ((SyntaxTrivia trivia, bool leading) in whitespaceRun)
                {
                    (leading ? leadingResult : trailingResult).Add(
                        trivia.IsKind(SyntaxKind.EndOfLineTrivia) && options.LineEnding != EndOfLine.Infer
                            ? newLine
                            : trivia
                    );
                }
            }
            else if (newLineRequired || lineBreak)
            {
                if (!EmitPreservedBreaks(boundaryCount) && !atLineStart)
                {
                    finalSeparatorResult.Add(boundaryLineEnding ?? newLine);
                }

                if (indentation.Length > 0)
                {
                    leadingResult.Add(SyntaxFactory.Whitespace(indentation));
                }
            }
            else
            {
                foreach ((SyntaxTrivia whitespace, bool leading) in horizontalWhitespace)
                {
                    (leading ? leadingResult : trailingResult).Add(whitespace);
                }
            }

            // Check the joined sequence first: Roslyn may assign the same whitespace to either side,
            // and that bookkeeping difference must not produce a diagnostic. Only an actual formatting
            // change needs the per-owner Changed results below. These are bounded comparison passes,
            // not repeated subtree scans or whole-boundary string allocations.
            if (
                !HasTriviaChanges(
                    trailingTrivia,
                    leadingTrivia,
                    trailingResult,
                    leadingResult,
                    sourceText,
                    cancellationToken
                )
            )
            {
                return (trailingTrivia, false, leadingTrivia, false);
            }

            return (
                SyntaxFactory.TriviaList(trailingResult),
                HasTriviaChanges(trailingTrivia, trailingResult, sourceText, cancellationToken),
                SyntaxFactory.TriviaList(leadingResult),
                HasTriviaChanges(leadingTrivia, leadingResult, sourceText, cancellationToken)
            );

            // Appends the captured whitespace run through its last EOL when grouping must be preserved.
            // position is the next trivia's boundary index (or boundaryCount before the following token);
            // it selects whether the run is inside a protected directive partition.
            // Keeps each emitted trivia's trailing/leading ownership, applying configured EOLs only.
            // Leaves the final indentation prefix to the caller and does not clear the buffered run.
            // Input/result examples, with escapes identifying exact whitespace:
            // BetweenStatements, atLineStart = false, run = "  \n\n    ": emits "\n\n", returns true.
            // Same run under Structural: emits nothing, returns false.
            // A run containing only spaces emits nothing and returns false even when preservation is enabled.
            // Gives the last emitted trivia the configured ending when it ends with a bare CR, so a following
            // configured LF does not read back as one CRLF with it.
            void ReplaceFinalBareCarriageReturn(List<SyntaxTrivia> result)
            {
                if (result.Count > 0 && newLine.IsEquivalentTo(SyntaxFactory.LineFeed) && result[result.Count - 1].EndsWithBareCarriageReturn())
                {
                    result[result.Count - 1] = result[result.Count - 1].WithFinalBreak(newLine);
                }
            }

            bool EmitPreservedBreaks(int position)
            {
                if (!layout.PreservesBlankLines(position, firstDirective, lastDirective))
                {
                    return false;
                }

                int firstBreak = whitespaceRun.FindIndex(item => item.Trivia.IsKind(SyntaxKind.EndOfLineTrivia));
                int lastBreak = whitespaceRun.FindLastIndex(item => item.Trivia.IsKind(SyntaxKind.EndOfLineTrivia));

                // CR followed immediately by LF is parsed as ONE line ending, so normalizing the next empty line
                // to LF would erase it: "#nullable enable\r\r" -> "#nullable enable\r\n". The directive's
                // own CR takes the configured ending too.
                if (atLineStart && firstBreak == 0 && options.LineEnding != EndOfLine.Infer)
                {
                    ReplaceFinalBareCarriageReturn(whitespaceRun[0].Leading ? leadingResult : trailingResult);
                }

                // Preserve blank-line contents and ordering, but the final prefix is owned indentation.
                // A directive has already terminated its line, so whitespace before the first EOL
                // in that partition belongs to a blank line rather than trailing code whitespace.
                for (int index = atLineStart ? 0 : firstBreak; firstBreak >= 0 && index <= lastBreak; index++)
                {
                    (SyntaxTrivia trivia, bool leading) = whitespaceRun[index];

                    (leading ? leadingResult : trailingResult).Add(
                        trivia.IsKind(SyntaxKind.EndOfLineTrivia) && options.LineEnding != EndOfLine.Infer
                            ? newLine
                            : trivia
                    );
                }

                return firstBreak >= 0;
            }
        }

        /// <summary>
        /// Reindents a token and its standalone leading comments to the same configured level.
        /// Returns leading trivia for the caller to apply; token text and trailing trivia are preserved.
        /// </summary>
        /// <example>
        /// For the return keyword, with space indentation and indentCount 0:
        /// <code>
        /// // Before:
        ///     // Finished.
        ///     return;
        /// // After applying the returned leading trivia (Changed = true):
        /// // Finished.
        /// return;
        /// </code>
        /// </example>
        internal (SyntaxTriviaList TrivialList, bool Changed) ReformatLeadingTrivia(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            token.AsSyntaxNodeOrToken().ReformatLeadingTrivia(options, indentCount, newLine, cancellationToken);

        /// <summary>
        /// Reindents standalone leading comments at indentCount and the token at lastIndentCount.
        /// Use separate levels for interior comments before a closing delimiter; the caller applies the returned trivia.
        /// </summary>
        /// <example>
        /// For M's closing brace, with four-space indentation, indentCount 2, and lastIndentCount 1:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M()
        ///     {
        /// // Finished.
        /// }
        /// }
        /// // After applying the returned leading trivia (Changed = true):
        /// class C
        /// {
        ///     void M()
        ///     {
        ///         // Finished.
        ///     }
        /// }
        /// </code>
        /// </example>
        internal (SyntaxTriviaList TrivialList, bool Changed) ReformatLeadingTrivia(
            FormattingOptions options,
            uint indentCount,
            uint lastIndentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            token.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    options,
                    indentCount,
                    lastIndentCount,
                    newLine,
                    cancellationToken
                );
    }

    /// <summary>
    /// Detects changes in trivia count, kind, length, or whitespace/EOL text, including equal-length replacements.
    /// Reused trivia is unchanged by identity; a different non-whitespace trivia is treated as changed without scanning its contents.
    /// </summary>
    /// <remarks>
    /// The supplied source text must contain the original trivia and any tree-backed replacements.
    /// Detached replacement whitespace is compared using its own text.
    /// </remarks>
    /// <example>
    /// Comparing one-item lists; escapes distinguish equal-length line endings:
    /// <code>
    /// // Original: EndOfLine("\r"); normalized: EndOfLine("\n"). Result: true.
    /// // Original: whitespace("  "); normalized: newly created whitespace("  "). Result: false.
    /// // Original and normalized contain the same comment trivia instance. Result: false.
    /// </code>
    /// </example>
    private static bool HasTriviaChanges(
        SyntaxTriviaList original,
        List<SyntaxTrivia> normalized,
        SourceText sourceText,
        CancellationToken cancellationToken
    )
    {
        if (original.Count != normalized.Count)
        {
            return true;
        }

        for (int index = 0; index < original.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (HasTriviaChange(original[index], normalized[index], sourceText))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Compares a complete boundary without materializing either joined sequence.
    /// Moving unchanged trivia between trailing and leading ownership is not a formatting change.
    /// </summary>
    private static bool HasTriviaChanges(
        SyntaxTriviaList originalTrailing,
        SyntaxTriviaList originalLeading,
        List<SyntaxTrivia> normalizedTrailing,
        List<SyntaxTrivia> normalizedLeading,
        SourceText sourceText,
        CancellationToken cancellationToken
    )
    {
        int count = originalTrailing.Count + originalLeading.Count;

        if (count != normalizedTrailing.Count + normalizedLeading.Count)
        {
            return true;
        }

        for (int index = 0; index < count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            SyntaxTrivia current = GetBoundaryTrivia(originalTrailing, originalLeading, index);

            SyntaxTrivia expected =
                index < normalizedTrailing.Count
                    ? normalizedTrailing[index]
                    : normalizedLeading[index - normalizedTrailing.Count];

            if (HasTriviaChange(current, expected, sourceText))
            {
                return true;
            }
        }

        return false;
    }

    private static SyntaxTrivia GetBoundaryTrivia(SyntaxTriviaList trailing, SyntaxTriviaList leading, int index) =>
        index < trailing.Count
            ? trailing[index]
            : leading[index - trailing.Count];

    /// <summary>
    /// Compares trivia identity first, then kind/length and exact whitespace bytes.
    /// Equal-length CR/LF or tab/space substitutions count as changes; reused comments need no text scan.
    /// </summary>
    private static bool HasTriviaChange(
        SyntaxTrivia current,
        SyntaxTrivia expected,
        SourceText sourceText
    )
    {
        // Preserved comments/directives/disabled text still refer to their original trivia;
        // comparing that identity avoids scanning or allocating their contents.
        if (current == expected)
        {
            return false;
        }

        if (current.RawKind != expected.RawKind || current.FullSpan.Length != expected.FullSpan.Length)
        {
            return true;
        }

        if (current.Kind() is not (SyntaxKind.WhitespaceTrivia or SyntaxKind.EndOfLineTrivia))
        {
            return true;
        }

        // Replacement whitespace cannot be compared by identity. Equal kind/length can still
        // hide tabs versus spaces or LF versus CR, so inspect only these whitespace characters.
        // Generated indentation can contain tabs plus a space remainder. Inspect only this
        // whitespace trivia's exact text; never serialize the owning node or boundary.
        string? replacementText = expected.SyntaxTree is null ? expected.ToFullString() : null;

        for (int character = 0; character < current.FullSpan.Length; character++)
        {
            char expectedCharacter =
                expected.SyntaxTree is not null
                    ? sourceText[expected.FullSpan.Start + character]
                    : replacementText![character];

            if (sourceText[current.FullSpan.Start + character] != expectedCharacter)
            {
                return true;
            }
        }

        return false;
    }

    extension(SyntaxNodeOrToken nodeOrToken)
    {
        /// <summary>
        /// Converts one structural indentation level to the configured prefix for both leading comments and code.
        /// Returns normalized leading trivia without replacing the node or token; internal and trailing trivia remain untouched.
        /// </summary>
        /// <example>
        /// For either this top-level return statement or its return keyword, with indentCount 0:
        /// <code>
        /// // Before:
        ///     // Finished.
        ///     return;
        /// // After applying the returned leading trivia (Changed = true):
        /// // Finished.
        /// return;
        /// </code>
        /// </example>
        internal (SyntaxTriviaList TrivialList, bool Changed) ReformatLeadingTrivia(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            nodeOrToken
                .ReformatLeadingTrivia(
                    expectedIndentation: options.GetIndentation(indentCount),
                    options.IndentStyle,
                    options.IndentSize,
                    newLine,
                    cancellationToken
                );

        /// <summary>
        /// Converts separate comment and code indentation levels to configured prefixes before normalizing leading trivia.
        /// indentCount controls standalone comments; lastIndentCount controls the following code's final prefix.
        /// </summary>
        /// <example>
        /// For M's closing-brace token, with four-space indentation, indentCount 2, and lastIndentCount 1:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M()
        ///     {
        /// // Finished.
        /// }
        /// }
        /// // After applying the returned leading trivia (Changed = true):
        /// class C
        /// {
        ///     void M()
        ///     {
        ///         // Finished.
        ///     }
        /// }
        /// </code>
        /// </example>
        internal (SyntaxTriviaList TrivialList, bool Changed) ReformatLeadingTrivia(
            FormattingOptions options,
            uint indentCount,
            uint lastIndentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            nodeOrToken
                .ReformatLeadingTrivia(
                    expectedIndentation: options.GetIndentation(indentCount),
                    expectedLastIndentation: options.GetIndentation(lastIndentCount),
                    options.IndentStyle,
                    options.IndentSize,
                    newLine,
                    cancellationToken
                );

        /// <summary>
        /// Reindents standalone leading comments and the following code with the same literal indentation prefix.
        /// Returns leading trivia for the caller to apply; neither the syntax interior nor its trailing trivia is rewritten.
        /// </summary>
        /// <example>
        /// For the return statement, with <c>expectedIndentation = "        "</c> and four-space indentation:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M()
        ///     {
        /// // explanation
        /// return;
        ///     }
        /// }
        /// // After applying the returned leading trivia (Changed = true):
        /// class C
        /// {
        ///     void M()
        ///     {
        ///         // explanation
        ///         return;
        ///     }
        /// }
        /// </code>
        /// </example>
        internal (SyntaxTriviaList TrivialList, bool Changed) ReformatLeadingTrivia(
            string expectedIndentation,
            IndentStyle indentStyle,
            uint indentSize,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
            => nodeOrToken.ReformatLeadingTrivia(
                expectedIndentation,
                expectedIndentation,
                indentStyle,
                indentSize,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Reindents leading trivia using one prefix for standalone comments and another for the final code token.
        /// Keeps leading comments above code, shifting multiline-comment indentation while preserving text and internal EOLs.
        /// </summary>
        /// <remarks>
        /// Existing exterior line breaks and directive prefixes are preserved. <paramref name="newLine"/>
        /// supplies only required new breaks. The result does not change the node/token until the caller applies it.
        /// Whitespace-only leading trivia on inline code remains horizontal spacing, not indentation.
        /// </remarks>
        /// <example>With four-space indentation, an inline method start remains unchanged (Changed = false):
        /// <code>
        /// // Before:
        /// class C { void M() { } }
        /// // After:
        /// class C { void M() { } }
        /// </code></example>
        /// <example>
        /// For the method body's closing brace, use eight spaces for <c>expectedIndentation</c>
        /// and four for <c>expectedLastIndentation</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M()
        ///     {
        /// // End of body.
        /// }
        /// }
        /// // After applying the returned leading trivia (Changed = true):
        /// class C
        /// {
        ///     void M()
        ///     {
        ///         // End of body.
        ///     }
        /// }
        /// </code>
        /// </example>
        internal (SyntaxTriviaList TrivialList, bool Changed) ReformatLeadingTrivia(
            string expectedIndentation,
            string expectedLastIndentation,
            IndentStyle indentStyle,
            uint indentSize,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxTriviaList triviaList = nodeOrToken.GetLeadingTrivia();
            SyntaxToken firstToken = nodeOrToken.IsNode ? nodeOrToken.AsNode()!.GetFirstToken() : nodeOrToken.AsToken();

            if (firstToken.IsFrozenToken())
            {
                return (triviaList, false);
            }

            // An absent inline prefix is not missing indentation. Keep this distinction shared
            // so absorbing a declaration under a new formatting root cannot add inline spaces.
            if (!nodeOrToken.IsLeading(cancellationToken)
                && triviaList.All(static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia))
            )
            {
                return (triviaList, false);
            }

            if (triviaList.Count == 0)
            {
                return expectedLastIndentation.Length == 0
                    ? (TrivialList: default, Changed: false)
                    : (
                        TrivialList: SyntaxFactory.TriviaList(SyntaxFactory.Whitespace(expectedLastIndentation)),
                        Changed: true
                    );
            }

            bool changesExist = false;
            int? commentIndentationDelta = null;
            int frozenPrefixEnd = triviaList.GetLastPragmaRestoreIndex();

            List<SyntaxTrivia> newTrivia = new(triviaList.Count + 2);

            for (int index = 0; index < triviaList.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                SyntaxTrivia trivia = triviaList[index];

                if (index <= frozenPrefixEnd)
                {
                    newTrivia.Add(trivia);
                    continue;
                }

                // Roslyn stores directive indentation outside its structured trivia.
                // Keep that prefix with the directive rather than treating it as owned indentation.
                if (trivia.IsKind(SyntaxKind.WhitespaceTrivia)
                    && index + 1 < triviaList.Count
                    && triviaList[index + 1].IsDirective
                )
                {
                    newTrivia.Add(trivia);
                    continue;
                }

                // A whitespace-only line keeps no whitespace: it is a blank line, not indentation.
                if (trivia.IsKind(SyntaxKind.WhitespaceTrivia)
                    && (index == 0 || triviaList[index - 1].IsEndOfLine())
                    && index + 1 < triviaList.Count
                    && triviaList[index + 1].IsKind(SyntaxKind.EndOfLineTrivia)
                )
                {
                    changesExist = true;
                    continue;
                }

                string triviaExpectedIndentation =
                    (index == triviaList.Count - 1)
                    && trivia.IsKind(SyntaxKind.WhitespaceTrivia)
                        ? expectedLastIndentation
                        : expectedIndentation;

                if (trivia.IsKind(SyntaxKind.WhitespaceTrivia)
                    // Guarantee that it is not whitespaces between comments `/* */ /* */` or `/* */ // Comment`
                    && (index == 0 || triviaList[index - 1].IsEndOfLine())
                )
                {
                    // Compare only the indentation trivia: equal lengths can hide a tabs/spaces mismatch.
                    if (trivia.ToFullString() == triviaExpectedIndentation)
                    {
                        newTrivia.Add(trivia);
                    }
                    else
                    {
                        // If no indentation expected, then whitespaces should be skipped
                        if (triviaExpectedIndentation.Length > 0)
                        {
                            newTrivia.Add(SyntaxFactory.Whitespace(triviaExpectedIndentation));
                        }
                        changesExist = true;
                    }

                    continue;
                }

                // The case when there were no indentation, but now they must be added
                if (triviaExpectedIndentation.Length > 0
                    && trivia.Kind()
                        is SyntaxKind.SingleLineCommentTrivia
                        or SyntaxKind.MultiLineCommentTrivia
                        or SyntaxKind.SingleLineDocumentationCommentTrivia
                        or SyntaxKind.MultiLineDocumentationCommentTrivia
                    // Guarantee that it is not second comment in `/* */ /* */` or `/* */ // Comment` case
                    && (index == 0 || triviaList[index - 1].IsEndOfLine())
                )
                {
                    newTrivia.Add(SyntaxFactory.Whitespace(triviaExpectedIndentation));
                    changesExist = true;
                }

                if (trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia))
                {
                    commentIndentationDelta = null;

                    SyntaxTrivia formatted = ReindentDocumentationLines(trivia, expectedIndentation, cancellationToken);

                    changesExist |= formatted != trivia;
                    newTrivia.Add(formatted);

                    continue;
                }

                if (trivia.Kind()
                    is SyntaxKind.SingleLineCommentTrivia
                    or SyntaxKind.MultiLineCommentTrivia
                    or SyntaxKind.MultiLineDocumentationCommentTrivia
                )
                {
                    commentIndentationDelta ??=
                        GetCommentIndentationDelta(trivia, expectedIndentation, indentSize, cancellationToken);

                    SyntaxTrivia formatted =
                        ReindentMultilineComment(trivia, commentIndentationDelta.Value, indentStyle, indentSize, cancellationToken);

                    changesExist |= formatted != trivia;
                    newTrivia.Add(formatted);
                }
                else
                {
                    // An explicit line ending or structured trivia ends the adjacent comment group.
                    if (!trivia.IsKind(SyntaxKind.WhitespaceTrivia))
                    {
                        commentIndentationDelta = null;
                    }

                    newTrivia.Add(trivia);
                }
            }

            // Force the final trivia shape into newline + expected indentation so the value starts on
            // the canonical anchor column even after comment preservation.
            // But only if there is at least one trivia,
            // otherwise that's a no trivia case with syntax item position at 0 line index
            if (newTrivia.Count > 0)
            {
                int lastTriviaIndex = newTrivia.Count - 1;
                SyntaxTrivia lastTrivia = newTrivia[lastTriviaIndex];

                if (lastTrivia.IsKind(SyntaxKind.WhitespaceTrivia))
                {
                    int preLastTriviaIndex = newTrivia.Count - 2;
                    // Multiline comment followed by whitespaces, the nodeOrToken must be on a new line
                    if (preLastTriviaIndex >= 0
                        && !newTrivia[preLastTriviaIndex].IsEndOfLine())
                    {
                        newTrivia.Insert(newTrivia.Count - 1, newLine);
                        changesExist = true;
                    }

                    if (lastTrivia.ToFullString() != expectedLastIndentation)
                    {
                        lastTriviaIndex = newTrivia.Count - 1;
                        newTrivia[lastTriviaIndex] = SyntaxFactory.Whitespace(expectedLastIndentation);
                        changesExist = true;
                    }
                }
                else
                {
                    if (!lastTrivia.IsEndOfLine())
                    {
                        newTrivia.Add(newLine);
                        changesExist = true;
                    }

                    if (expectedLastIndentation.Length > 0)
                    {
                        newTrivia.Add(SyntaxFactory.Whitespace(expectedLastIndentation));
                        changesExist = true;
                    }
                }
            }

            if (changesExist)
            {
                return (SyntaxFactory.TriviaList(newTrivia), true);
            }

            return (triviaList, false);
        }
    }

    /// <summary>
    /// Computes the visual-width shift from a standalone comment's authored indentation to the requested prefix.
    /// Returns zero when any non-whitespace text precedes the comment on its line, protecting trailing-comment interiors.
    /// </summary>
    /// <example>
    /// With an eight-space expected prefix and indentSize 4, this comment yields +4:
    /// <code>
    ///     /* explanation */
    /// </code>
    /// This comment yields 0 because code precedes it, regardless of the requested prefix:
    /// <code>
    /// int value; /* explanation */
    /// </code>
    /// </example>
    private static int GetCommentIndentationDelta(
        SyntaxTrivia trivia,
        string expectedIndentation,
        uint indentSize,
        CancellationToken cancellationToken
    )
    {
        SourceText text = trivia.SyntaxTree!.GetText(cancellationToken);
        // A documentation comment's span excludes its /** or /// exterior; the full span starts at it.
        int start = trivia.FullSpan.Start;
        int lineStart = text.Lines.GetLineFromPosition(start).Start;
        (uint indentation, int contentStart) =
            text.MeasureLeadingIndentation(TextSpan.FromBounds(lineStart, start), indentSize);

        if (contentStart != start)
        {
            // A code token before the comment makes it trailing, not a standalone indentation owner.
            return 0;
        }

        int expectedWidth = 0;
        foreach (char character in expectedIndentation)
        {
            expectedWidth += character == '\t' ? (int)indentSize : 1;
        }

        return expectedWidth - (int)indentation;
    }

    /// <summary>
    /// Gives every continuation line of a <c>///</c> documentation comment the supplied indentation, keeping the
    /// text from <c>///</c> on verbatim, so the comment moves as one block. The first line's indentation is
    /// separate whitespace trivia and stays with the caller.
    /// </summary>
    /// <example>With <c>expectedIndentation</c> of four spaces:
    /// <code>
    /// // Before:
    /// /// &lt;summary&gt;
    /// /// Text.
    /// // After (continuation lines only; the caller indents the first):
    /// /// &lt;summary&gt;
    ///     /// Text.
    /// </code></example>
    private static SyntaxTrivia ReindentDocumentationLines(
        SyntaxTrivia trivia,
        string expectedIndentation,
        CancellationToken cancellationToken
    )
    {
        string text = trivia.ToFullString();
        StringBuilder builder = new(text.Length + expectedIndentation.Length * 4);
        int position = 0;

        while (position < text.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // C# line terminators: CR, LF, next line, line separator, paragraph separator.
            int lineEnd = text.IndexOfAny(['\r', '\n', '\u0085', '\u2028', '\u2029'], position);

            if (lineEnd < 0)
            {
                builder.Append(text, position, text.Length - position);
                break;
            }

            int nextLine =
                lineEnd + (text[lineEnd] == '\r' && lineEnd + 1 < text.Length && text[lineEnd + 1] == '\n' ? 2 : 1);

            builder.Append(text, position, nextLine - position);

            int contentStart = nextLine;

            // Any C# whitespace, such as an em space, belongs to the line's indentation.
            while (contentStart < text.Length && SyntaxFacts.IsWhitespace(text[contentStart]))
            {
                contentStart++;
            }

            if (contentStart < text.Length)
            {
                builder.Append(expectedIndentation);
            }

            position = contentStart;
        }

        string reindented = builder.ToString();

        return reindented == text
            ? trivia
            : SyntaxFactory.ParseLeadingTrivia(reindented).First(static parsed => parsed.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia));
    }

    /// <summary>
    /// Shifts nonblank continuation lines inside a multiline comment, ordinary or <c>/** */</c> documentation, by the
    /// supplied visual-width delta, so the comment moves as one block.
    /// The caller owns first-line placement; comment text, blank-line bytes, and original line endings are preserved.
    /// </summary>
    /// <remarks>
    /// Negative shifts stop at column zero. A zero delta, another trivia kind, or a single-line comment
    /// returns the original trivia. Tabs use fixed indentSize width; tab output retains a space remainder.
    /// </remarks>
    /// <example>
    /// With indentationDelta +4 and space indentation; only the comment trivia is replaced:
    /// <code>
    /// // Before:
    /// /* first
    ///    second */
    /// // After (the first line's exterior indentation is applied separately):
    /// /* first
    ///        second */
    /// </code>
    /// </example>
    private static SyntaxTrivia ReindentMultilineComment(
        SyntaxTrivia trivia,
        int indentationDelta,
        IndentStyle indentStyle,
        uint indentSize,
        CancellationToken cancellationToken
    )
    {
        if (indentationDelta == 0
            || trivia.Kind() is not (SyntaxKind.MultiLineCommentTrivia or SyntaxKind.MultiLineDocumentationCommentTrivia)
            || !trivia.FullSpan.IsMultiline(trivia.SyntaxTree!, cancellationToken))
        {
            return trivia;
        }

        // Only this comment's exact text is needed. Rebuild leading whitespace on continuation
        // lines while retaining their text, non-leading tabs, blank lines, and original EOL bytes.
        string comment = trivia.ToFullString();
        SourceText text = SourceText.From(comment);
        StringBuilder result = new(comment.Length);
        bool changed = false;

        foreach (TextLine line in text.Lines)
        {
            cancellationToken.ThrowIfCancellationRequested();
            (uint indentationWidth, int contentStart) = text.MeasureLeadingIndentation(line.Span, indentSize);
            int indentation = (int)indentationWidth;

            // The caller places the first line. Whitespace-only interior lines keep their exact bytes.
            int expectedWidth = Math.Max(0, indentation + indentationDelta);
            if (line.Start == 0 || contentStart == line.End || expectedWidth == indentation)
            {
                result.Append(comment, line.Start, line.SpanIncludingLineBreak.Length);
                continue;
            }

            if (indentStyle == IndentStyle.Tab)
            {
                result.Append('\t', expectedWidth / (int)indentSize);
                result.Append(' ', expectedWidth % (int)indentSize);
            }
            else
            {
                result.Append(' ', expectedWidth);
            }

            result.Append(comment, contentStart, line.EndIncludingLineBreak - contentStart);
            changed = true;
        }

        if (!changed)
        {
            return trivia;
        }

        // A documentation comment is structured trivia; parse it back so it keeps its kind.
        return trivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia)
            ? SyntaxFactory.ParseLeadingTrivia(result.ToString())
                .First(static parsed => parsed.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia))
            : SyntaxFactory.Comment(result.ToString());
    }

    /// <summary>
    /// Treats direct EOLs, line documentation, and directives as line terminators when placing following code.
    /// Structured documentation and directive trivia carry their own terminating break.
    /// </summary>
    /// <example>
    /// <code>
    /// // EndOfLineTrivia: true.
    /// // SingleLineDocumentationCommentTrivia or a #region directive: true.
    /// // WhitespaceTrivia or /* ordinary comment */: false.
    /// </code>
    /// </example>
    private static bool IsEndOfLine(this SyntaxTrivia trivia) =>
        trivia.IsKind(SyntaxKind.EndOfLineTrivia)
        || trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
        || trivia.IsDirective;
}
