using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class TypeParameterConstraintClauseSyntaxExtensions
{
    extension(TypeParameterConstraintClauseSyntax node)
    {
        /// <summary>
        /// Settles clause-owned boundaries before expanding a remaining single-line clause for syntax or full-line width.
        /// The host has established clause placement and completed its earlier width reductions.
        /// Constraint interiors and both exterior boundaries remain unchanged.
        /// </summary>
        /// <example>At baseline 1 and max_line_length = 25:
        /// <code><![CDATA[
        /// // Before:
        /// class C<T>
        ///     where T : class, new()
        /// { }
        /// // After:
        /// class C<T>
        ///     where T
        ///         : class,
        ///             new()
        /// { }
        /// // Before and after (unchanged at max_line_length = 26):
        /// class C<T>
        ///     where T : class, new()
        /// { }
        /// ]]></code></example>
        internal (TypeParameterConstraintClauseSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            (TypeParameterConstraintClauseSyntax normalized, bool changed) =
                node.ReformatStructure(options, indentCount, newLine, cancellationToken);

            if (
                normalized.WillBeMultiline(cancellationToken)
                || (
                    !normalized.ExceedsCompactWidth(options, cancellationToken)
                    // A leading clause is measured in context, since a detached one would lose the code after it on
                    // its line; an inline clause leaves the header's width to the declaration. Its remaining breaks
                    // will join, so a clause that still spans lines also measures as joined.
                    && !(
                        indentationWalker.IsLeading(node)
                            ? indentationWalker.IsMaxLineLengthExceeded(node, normalized, options)
                                || (
                                    normalized.HasMultilineSpan(cancellationToken)
                                    && indentationWalker.IsJoinedMaxLineLengthExceeded(
                                        node,
                                        normalized,
                                        normalized.WhereKeyword,
                                        normalized.GetLastToken(),
                                        options
                                    )
                                )
                            : normalized.WhereKeyword.IsMaxLineLengthExceeded(options, cancellationToken)
                    )
                )
            )
            {
                return (normalized, changed);
            }

            (TypeParameterConstraintClauseSyntax result, bool expanded) =
                normalized.ReformatCore(options, indentCount, true, newLine, cancellationToken);

            return (result, changed || expanded);
        }

        /// <summary>Predicts a multiline clause from retained breaks or its independent compact width limit.</summary>
        /// <example><code>
        /// where T : class, new() // false
        /// where T : class, System.Collections.Generic.IEnumerable&lt;T&gt;, new() // true
        /// </code></example>
        internal bool WillBeMultiline(FormattingOptions options, CancellationToken cancellationToken) =>
            node.WillBeMultiline(cancellationToken) || node.ExceedsCompactWidth(options, cancellationToken);

        /// <summary>Measures from <c>where</c> through the final constraint, including inline trivia.</summary>
        /// <example><code>
        /// where /* name */ T  : /* first */ class, IA, new()  // false (50)
        /// where /* name */ T  : /* first */ class, IA,  new() // true (51)
        /// </code></example>
        private bool ExceedsCompactWidth(FormattingOptions options, CancellationToken cancellationToken) =>
            // Breaks that stay are caught by the multiline prediction, so the range measures as joined.
            node.WhereKeyword.IsJoinedSyntaxWidthExceeded(node.GetLastToken(), 50, options.IndentSize, cancellationToken);

        /// <summary>
        /// Normalizes direct prefix boundaries one level beyond where, and constraint/comma boundaries one level beyond
        /// the colon.
        /// Preserves parent-owned clause placement, exterior trivia, and opaque constraint interiors.
        /// </summary>
        /// <example>With default options and parent-established baseline 1:
        /// <code><![CDATA[
        /// // Before:
        /// class C<T>
        ///     where T : class,
        /// new()
        /// { }
        /// // After:
        /// class C<T>
        ///     where T
        ///         : class,
        ///             new()
        /// { }
        /// // Before (the clause is canonical and a comment protects the first constraint's separation):
        /// class C<T>
        ///     where T
        ///         : // guard
        ///             class
        /// { }
        /// // After (unchanged, Changed = false):
        /// class C<T>
        ///     where T
        ///         : // guard
        ///             class
        /// { }
        /// ]]></code></example>
        internal (TypeParameterConstraintClauseSyntax Node, bool Changed) ReformatStructure(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatCore(options, indentCount, false, newLine, cancellationToken);

        /// <summary>
        /// Applies structural normalization or the clause's selected width expansion, joining only eligible boundaries.
        /// Detached commas join their preceding constraints across whitespace; protective trivia retains separation.
        /// </summary>
        /// <example>At baseline 1 with default options:
        /// <code><![CDATA[
        /// // Before:
        /// class C<T>
        ///     where T
        ///         : class
        ///         , new()
        /// { }
        /// // After:
        /// class C<T>
        ///     where T
        ///         : class,
        ///             new()
        /// { }
        /// // Before and after (unchanged: the comment protects comma separation):
        /// class C<T>
        ///     where T
        ///         : class // guard
        ///             ,
        ///             new()
        /// { }
        /// ]]></code></example>
        private (TypeParameterConstraintClauseSyntax Node, bool Changed) ReformatCore(
            FormattingOptions options,
            uint indentCount,
            bool expandForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (node, bool joined) = node.JoinFirstConstraint(cancellationToken);
            bool expanded = expandForWidth || node.WillBeMultiline(cancellationToken);
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];
            uint prefixIndentCount = indentCount + 1;
            uint constraintIndentCount = prefixIndentCount + 1;
            NormalizeBoundary(node.WhereKeyword, node.Name, prefixIndentCount, false);
            NormalizeBoundary(node.Name.GetLastToken(), node.ColonToken, prefixIndentCount, expanded);
            SyntaxToken previous = node.ColonToken;
            bool first = true;

            // Merge both edges against one snapshot: a keyword constraint can be a single token.
            foreach (SyntaxNodeOrToken part in node.Constraints.GetWithSeparators())
            {
                cancellationToken.ThrowIfCancellationRequested();

                NormalizeBoundary(
                    previous,
                    part,
                    constraintIndentCount,
                    expanded && part.IsNode && !first,
                    joinComma: part.IsToken
                );

                previous = part.IsNode ? part.AsNode()!.GetLastToken() : part.AsToken();
                first = false;
            }

            if (replacements.Count > 0)
            {
                node = node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]);
            }

            // Canonical colon movement can make a previously trailing boundary eligible in this fix.
            (node, bool rejoined) = node.JoinFirstConstraint(cancellationToken);
            return (node, joined || replacements.Count > 0 || rejoined);

            // Only boundary edges move; a constraint's descendant lines never shift with its start.
            void NormalizeBoundary(
                SyntaxToken preceding,
                SyntaxNodeOrToken following,
                uint boundaryIndentCount,
                bool required,
                bool joinComma = false
            )
            {
                (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                    preceding.ReformatBoundaryTrivia(
                        following,
                        BoundaryLayout.Structural(boundaryIndentCount, required),
                        options,
                        newLine,
                        cancellationToken
                    );

                if (joinComma)
                {
                    (SyntaxTriviaList joinedTrailing, SyntaxTriviaList joinedLeading, bool boundaryJoined) =
                        preceding.JoinWhitespaceOnlyBoundary(following, default, cancellationToken);

                    if (boundaryJoined)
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
                    SyntaxToken token = following.IsNode ? following.AsNode()!.GetFirstToken() : following.AsToken();

                    SyntaxToken current =
                        replacements.TryGetValue(token, out SyntaxToken replacement) ? replacement : token;

                    replacements[token] = current.WithLeadingTrivia(leading);
                }
            }
        }

        /// <summary>
        /// Joins only a leading colon to the first constraint, preserving barriers and inline spacing.
        /// Name/constraint interiors and trailing-colon boundaries remain unchanged.
        /// </summary>
        /// <example>With parent-established baseline 1, applying only this join:
        /// <code><![CDATA[
        /// // Before:
        /// class C<T>
        ///     where T
        ///         :
        ///         class
        /// { }
        /// // After:
        /// class C<T>
        ///     where T
        ///         : class
        /// { }
        /// // Before:
        /// class C<T>
        ///     where T
        ///         : // guard
        ///             class
        /// { }
        /// // After (unchanged, Changed = false):
        /// class C<T>
        ///     where T
        ///         : // guard
        ///             class
        /// { }
        /// ]]></code></example>
        internal (TypeParameterConstraintClauseSyntax Node, bool Changed) JoinFirstConstraint(CancellationToken cancellationToken)
        {
            if (node.Constraints.Count == 0
                || node.Name.GetLastToken()
                    .Span
                    .ConnectsOnTheSameLineWith(
                        node.ColonToken.Span,
                        node.SyntaxTree,
                        cancellationToken
                    )
            )
            {
                return (node, false);
            }

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                node.ColonToken.JoinWhitespaceOnlyBoundary(
                    node.Constraints[0], SyntaxFactory.TriviaList(SyntaxFactory.Space), cancellationToken
                );

            return changed
                ? (
                    Node:
                        node.WithColonToken(node.ColonToken.WithTrailingTrivia(trailing))
                            .WithConstraints(
                                node.Constraints.Replace(
                                    node.Constraints[0],
                                    node.Constraints[0].WithLeadingTrivia(leading)
                                )
                            ),
                    Changed: true
                )
                : (Node: node, Changed: false);
        }

        /// <summary>
        /// Predicts whether this clause will be multiline after its own and its constraints' formatting: a break
        /// remains at a clause-owned boundary, or a constraint will stay multiline. A break its constraint's owner
        /// will join does not count. Read-only.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// where T : class, new()   // false
        /// where T : class
        ///     ?                    // false: the constraint joins its question token
        /// where T
        ///     : class              // true: a clause-owned break
        /// where T : class // keep
        ///     ?                    // true: the guarded constraint stays multiline
        /// ]]></code></example>
        internal bool WillBeMultiline(CancellationToken cancellationToken)
        {
            SyntaxToken previous = node.WhereKeyword;

            SyntaxNodeOrToken[] parts =
                [node.Name, node.ColonToken, .. node.Constraints.GetWithSeparators()];

            foreach (SyntaxNodeOrToken part in parts)
            {
                cancellationToken.ThrowIfCancellationRequested();

                SyntaxToken first = part.IsNode ? part.AsNode()!.GetFirstToken() : part.AsToken();

                if (!previous.Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, cancellationToken)
                    || (part.AsNode() is TypeParameterConstraintSyntax constraint
                        && constraint.WillBeMultiline(cancellationToken))
                )
                {
                    return true;
                }

                previous = part.IsNode ? part.AsNode()!.GetLastToken() : part.AsToken();
            }

            return false;
        }
    }

    extension(TypeParameterConstraintSyntax constraint)
    {
        /// <summary>
        /// Predicts whether a constraint will be multiline after its own formatting, from its own tokens. Keyword,
        /// constructor and allows constraints answer from their layout rules, and a generic type constraint joins a
        /// whitespace-only break before its opener; other constraints keep their breaks.
        /// Read-only.
        /// </summary>
        /// <example>
        /// <code>
        /// new
        /// ()                       // false: the constructor constraint joins
        /// System.Collections // keep
        ///     .IEnumerable         // true
        /// </code></example>
        internal bool WillBeMultiline(CancellationToken cancellationToken) =>
            constraint switch
            {
                ClassOrStructConstraintSyntax keyword => keyword.WillBeMultiline(cancellationToken),
                ConstructorConstraintSyntax constructor => constructor.WillBeMultiline(cancellationToken),
                AllowsConstraintClauseSyntax allows => allows.WillBeMultiline(cancellationToken),
                TypeConstraintSyntax { Type: NameSyntax name } => StaysMultiline(name, cancellationToken),
                _ => constraint.HasMultilineSpan(cancellationToken)
            };

        /// <summary>
        /// Predicts from its own tokens whether a constraint's type name stays multiline after its owners' joins: a
        /// whitespace-only break before a generic name's opener or around a qualified name's dot joins; other breaks
        /// and other names keep their breaks. Read-only.
        /// </summary>
        /// <example>
        /// <code>
        /// Base
        ///     &lt;int&gt;          // false: the opener break joins
        /// System
        ///     .IDisposable    // false: the dot break joins
        /// System // keep
        ///     .IDisposable    // true
        /// </code></example>
        private static bool StaysMultiline(NameSyntax name, CancellationToken cancellationToken) =>
            name switch
            {
                GenericNameSyntax generic
                    => ((SyntaxNodeOrToken)generic.Identifier).StaysSeparatedFrom(
                        generic.TypeArgumentList,
                        cancellationToken
                    )
                    || generic.TypeArgumentList.HasMultilineSpan(cancellationToken),
                QualifiedNameSyntax qualified
                    => qualified.Left.GetLastToken().KeepsSeparatedFrom(qualified.DotToken, cancellationToken)
                    || qualified.DotToken.KeepsSeparatedFrom(qualified.Right.Identifier, cancellationToken)
                    || StaysMultiline(qualified.Left, cancellationToken)
                    || StaysMultiline(qualified.Right, cancellationToken),
                _ => name.HasMultilineSpan(cancellationToken)
            };
    }

    extension(TypeParameterConstraintClauseSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this type parameter constraint clause's own parts to the separators of Roslyn's
        /// default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// where  T  :  class ,  new()
        /// // After:
        /// where T : class, new()
        /// ]]></code></example>
        internal (TypeParameterConstraintClauseSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this type parameter constraint clause's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.WhereKeyword) => InlineSeparator.Space,
                _ when left.Is(node.Name) => InlineSeparator.Space,
                _ when left.Is(node.ColonToken) => InlineSeparator.Space,
                _ when left.IsIn(node.Constraints) => InlineSeparator.None,
                _ when left.IsSeparatorOf(node.Constraints) => InlineSeparator.Space,
                _ => null
            };
    }
}
