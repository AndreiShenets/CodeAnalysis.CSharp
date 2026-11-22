using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class AttributeListSyntaxExtensions
{
    extension(AttributeListSyntax node)
    {
        /// <summary>
        /// Normalizes owned boundaries, then expands a still-compact list exceeding the configured width.
        /// The host has placed the list on its own line. Measure the actual normalized replacement,
        /// including exterior trivia; no surrounding host text is needed for this placed-list operation.
        /// Already multiline and exhausted lists receive only required normalization.
        /// </summary>
        /// <example>With max_line_length = 40 after root placement:
        /// <code>
        /// // Before:
        /// [assembly: System.CLSCompliant(true), System.Reflection.AssemblyTitle("")]
        /// // After:
        /// [assembly:
        ///     System.CLSCompliant(true),
        ///     System.Reflection.AssemblyTitle("")
        /// ]
        /// // Before and after (unchanged: the compact line fits):
        /// [assembly: System.CLSCompliant(true)]
        /// </code></example>
        internal (AttributeListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            (AttributeListSyntax normalized, bool changed) =
                node.Reformat(options, indentCount, false, newLine, cancellationToken);

            if (!normalized.OpenBracketToken.Span.ConnectsOnTheSameLineWith(
                    normalized.CloseBracketToken.Span,
                    normalized.SyntaxTree,
                    cancellationToken
                )
                || !normalized.IsMaxLineLengthExceeded(options, normalized.OpenBracketToken, cancellationToken)
            )
            {
                return (normalized, changed);
            }

            (AttributeListSyntax result, bool widthChanged) =
                normalized.Reformat(options, indentCount, true, newLine, cancellationToken);

            return (result, changed || widthChanged);
        }

        /// <summary>
        /// Normalizes only list-owned target, entry, comma, and closing boundaries at the supplied
        /// opener baseline. Expands physical multiline lists or a caller-selected width fallback.
        /// Removes owned interior blank lines and joins separated commas across whitespace only.
        /// Preserves authored multiline shape, target detachment, inline spacing, punctuation, protected trivia,
        /// exterior grouping, and delegated target/name/argument interiors. Moves only child start boundaries.
        /// </summary>
        /// <example>
        /// With default options and indentCount = 1; the host has already separated its header:
        /// <code><![CDATA[
        /// // Before:
        /// class C
        /// {
        ///     [
        /// return: System.Diagnostics.CodeAnalysis.MaybeNull]
        ///     string M() => "";
        /// }
        /// // After:
        /// class C
        /// {
        ///     [
        ///         return:
        ///             System.Diagnostics.CodeAnalysis.MaybeNull
        ///     ]
        ///     string M() => "";
        /// }
        /// ]]></code>
        /// </example>
        /// <example>Comma joining retains multiline shape and respects comment barriers:
        /// <code>
        /// // Before:
        /// [assembly: System.CLSCompliant(true)
        ///
        /// , System.Reflection.AssemblyTitle("")]
        /// // After:
        /// [assembly:
        ///     System.CLSCompliant(true),
        ///     System.Reflection.AssemblyTitle("")
        /// ]
        /// // Before and after (unchanged: the comment protects comma separation):
        /// [assembly:
        ///     System.CLSCompliant(true) // retained
        ///     ,
        ///     System.Reflection.AssemblyTitle("")
        /// ]
        /// </code></example>
        /// <summary>
        /// Decides whether this list is authored multiline: a break remains between its direct parts, an attribute
        /// spans lines, or protective trivia keeps the target's <c>:</c> separated. A whitespace-only break inside
        /// the target joins, so it does not count.
        /// </summary>
        /// <example>
        /// <code>
        /// [method
        ///     : Obsolete]       // false: the target joins
        /// [A,
        ///     B]                // true: the comma / entry break is owned
        /// </code></example>
        private bool IsAuthoredMultiline(CancellationToken cancellationToken)
        {
            SyntaxToken previous = default;

            foreach (SyntaxNodeOrToken part in node.ChildNodesAndTokens())
            {
                if (part.FullSpan.IsEmpty)
                {
                    continue;
                }

                SyntaxToken first =
                    part.IsNode
                        ? part.AsNode()!.GetFirstToken()
                        : part.AsToken();

                if (previous.RawKind != 0
                    && !previous.Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, cancellationToken)
                )
                {
                    return true;
                }

                bool partMultiline =
                    part.AsNode() switch
                    {
                        AttributeTargetSpecifierSyntax target => target.WillBeMultiline(cancellationToken),
                        { } child => child.HasMultilineSpan(cancellationToken),
                        null => false
                    };

                if (partMultiline)
                {
                    return true;
                }

                previous =
                    part.IsNode
                        ? part.AsNode()!.GetLastToken()
                        : part.AsToken();
            }

            return false;
        }

        internal (AttributeListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint indentCount,
            bool expandForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool expanded = expandForWidth || node.IsAuthoredMultiline(cancellationToken);

            (AttributeListSyntax result, bool changed) = Normalize(node, expanded);

            // A shared comment-placement correction may detach the target or make a compact list
            // multiline. Reconcile against the actual replacement, never a descendant preview.
            if (changed)
            {
                bool resultExpanded = expanded || result.IsAuthoredMultiline(cancellationToken);

                (result, _) = Normalize(result, resultExpanded);
            }

            return (result, changed);

            // Each pass observes one immutable snapshot. Merge both trivia edges for tokens that
            // participate in adjacent boundaries, leaving every child interior unchanged.
            // With B = 0 and multiline = true, exterior placement is untouched:
            // Before:
            // [A, B
            // ]
            // After:
            // [
            //     A,
            //     B
            // ]
            (AttributeListSyntax Node, bool Changed) Normalize(AttributeListSyntax list, bool multiline)
            {
                Dictionary<SyntaxToken, SyntaxToken> replacements = [];
                SyntaxToken previous = list.OpenBracketToken;
                bool detachedTarget =
                    list.Target is not null
                    && !previous.Span.ConnectsOnTheSameLineWith(
                        list.Target.Identifier.Span,
                        list.SyntaxTree,
                        cancellationToken
                    );

                uint entryIndent = indentCount + (detachedTarget ? 2u : 1u);

                if (list.Target is not null)
                {
                    NormalizeBoundary(previous, list.Target, BoundaryLayout.Structural(indentCount + 1, false));
                    previous = list.Target.GetLastToken();
                }

                SyntaxNodeOrTokenList parts = list.Attributes.GetWithSeparators();

                for (int index = 0; index < parts.Count; index++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    SyntaxNodeOrToken part = parts[index];
                    bool required = multiline && part.IsNode;

                    NormalizeBoundary(
                        previous,
                        part,
                        BoundaryLayout.Structural(entryIndent, required),
                        joinComma: part.IsToken
                    );

                    previous = part.IsNode ? part.AsNode()!.GetLastToken() : part.AsToken();
                }

                NormalizeBoundary(
                    previous,
                    list.CloseBracketToken,
                    BoundaryLayout.Structural(indentCount, multiline).WithCommentIndent(indentCount + 1)
                );

                return replacements.Count == 0
                    ? (list, false)
                    : (list.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);

                // Normalize one owned boundary, merging its edges with adjacent edits. Comma joins
                // use the original snapshot so non-whitespace trivia always protects separation.
                // At entry level 1 with a required break:
                // Before:
                // [A, B]
                // After this comma / entry boundary alone:
                // [A,
                //     B]
                void NormalizeBoundary(
                    SyntaxToken preceding,
                    SyntaxNodeOrToken following,
                    BoundaryLayout layout,
                    bool joinComma = false
                )
                {
                    (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                        preceding.ReformatBoundaryTrivia(following, layout, options, newLine, cancellationToken);

                    if (joinComma)
                    {
                        (SyntaxTriviaList joinedTrailing, SyntaxTriviaList joinedLeading, bool joined) =
                            preceding.JoinWhitespaceOnlyBoundary(following, default, cancellationToken);

                        if (joined)
                        {
                            trailing = joinedTrailing;
                            leading = joinedLeading;
                            trailingChanged = true;
                            leadingChanged = true;
                        }
                    }

                    if (trailingChanged)
                    {
                        SyntaxToken current =
                            replacements.TryGetValue(preceding, out SyntaxToken replacement) ? replacement : preceding;

                        replacements[preceding] = current.WithTrailingTrivia(trailing);
                    }

                    if (leadingChanged)
                    {
                        SyntaxToken first = following.IsNode ? following.AsNode()!.GetFirstToken() : following.AsToken();
                        SyntaxToken current =
                            replacements.TryGetValue(first, out SyntaxToken replacement) ? replacement : first;

                        replacements[first] = current.WithLeadingTrivia(leading);
                    }
                }
            }
        }
    }

    extension(AttributeListSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this attribute list's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [ assembly:  System.CLSCompliant(true) ,  System.Reflection.AssemblyTitle("") ]
        /// // After:
        /// [assembly: System.CLSCompliant(true), System.Reflection.AssemblyTitle("")]
        /// ]]></code></example>
        internal (AttributeListSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this attribute list's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OpenBracketToken) => InlineSeparator.None,
                _ when left.IsIn(node.Attributes) => InlineSeparator.None,
                _ when left.Is(node.Target) => InlineSeparator.Space,
                _ when left.IsSeparatorOf(node.Attributes) => InlineSeparator.Space,
                _ => null
            };
    }
}
