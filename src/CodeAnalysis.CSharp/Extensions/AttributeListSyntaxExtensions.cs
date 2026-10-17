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
        /// Normalizes only list-owned target, entry, comma, and closing boundaries at the supplied
        /// opener baseline. Expands physical multiline lists or a caller-selected width fallback.
        /// Preserves target/comma detachment, exact inter-entry grouping, punctuation, exterior trivia,
        /// and delegated target/name/argument interiors. Moves only child start boundaries.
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
        internal (AttributeListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint indentCount,
            bool expandForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool expanded =
                expandForWidth
                || !node.OpenBracketToken.Span.ConnectsOnTheSameLineWith(node.CloseBracketToken.Span, node.SyntaxTree, cancellationToken);

            (AttributeListSyntax result, bool changed) = Normalize(node, expanded);

            // A shared comment-placement correction may detach the target or make a compact list
            // multiline. Reconcile against the actual replacement, never a descendant preview.
            if (changed)
            {
                bool resultExpanded =
                    expanded 
                    || !result.OpenBracketToken.Span.ConnectsOnTheSameLineWith(
                        result.CloseBracketToken.Span,
                        result.SyntaxTree,
                        cancellationToken
                    );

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
                    // A trailing comma belongs to the closing structural gap, not entry grouping.
                    bool preserveGrouping = index > 0 && (part.IsNode || index < parts.Count - 1);
                    bool required = multiline && part.IsNode;
                    BoundaryLayout layout =
                        preserveGrouping
                            ? BoundaryLayout.Grouped(entryIndent, required)
                            : BoundaryLayout.Structural(entryIndent, required);

                    NormalizeBoundary(previous, part, layout);
                    previous = part.IsNode ? part.AsNode()!.GetLastToken() : part.AsToken();
                }

                NormalizeBoundary(previous, list.CloseBracketToken, BoundaryLayout.Structural(indentCount, multiline));

                return replacements.Count == 0
                    ? (list, false)
                    : (list.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);

                // Normalize a single boundary at entry level 1 with a required break:
                // Before:
                // [A, B]
                // After this comma / entry boundary alone:
                // [A,
                //     B]
                void NormalizeBoundary(SyntaxToken preceding, SyntaxNodeOrToken following, BoundaryLayout layout)
                {
                    (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                        preceding.ReformatBoundaryTrivia(following, layout, options, newLine, cancellationToken);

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
}
