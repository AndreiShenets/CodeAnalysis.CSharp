using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class MethodDeclarationSyntaxExtensions
{
    extension(MethodDeclarationSyntax node)
    {
        /// <summary>
        /// Returns the first modifier, or the first return-type token when there are no modifiers; skips attributes.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// // Input method: [System.Obsolete] public void M() { }
        /// // Result: the public keyword token.
        /// // Input method: int M() => 0;
        /// // Result: the int keyword token.
        /// ]]></code>
        /// </example>
        internal SyntaxToken GetFirstHeaderToken() =>
            node.Modifiers.Count > 0
                ? node.Modifiers[0]
                : node.ReturnType.GetFirstToken();

        /// <summary>
        /// Separates the header from its final attribute list when the declaration itself is multiline.
        /// Preserves attribute interiors/grouping and all other header and body boundaries.
        /// </summary>
        /// <example>
        /// Four-space indentation and indentCount = 1, applying only the attribute/header boundary:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     [System.Obsolete] void M()
        ///     { }
        /// }
        /// // After:
        /// class C
        /// {
        ///     [System.Obsolete]
        ///     void M()
        ///     { }
        /// }
        /// </code>
        /// </example>
        internal (MethodDeclarationSyntax Node, bool Changed) ReformatAttributePlacement(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.AttributeLists.Count == 0
                || !node.HasMultilineHeaderOrBody(cancellationToken)
                || !node.AttributeLists.Last().GetLastToken().Span.ConnectsOnTheSameLineWith(
                    node.GetFirstHeaderToken().Span, node.SyntaxTree, cancellationToken
                )
                ? (node, false)
                : ReformatHeaderBoundaries(
                    node,
                    [node.AttributeLists.Last(), node.GetFirstHeaderToken()],
                    options,
                    indentCount,
                    newLineRequired: true,
                    newLine,
                    cancellationToken
                );

        /// <summary>
        /// Checks whether the actual source span from the first header token through the method terminator crosses lines.
        /// Excludes attributes and trivia after the terminator; does not predict future child expansion.
        /// </summary>
        /// <example>
        /// <code>
        /// // true:
        /// class C
        /// {
        ///     void M()
        ///     { }
        /// }
        /// // false:
        /// class C
        /// {
        ///     void M() { }
        /// }
        /// </code>
        /// </example>
        internal bool HasMultilineHeaderOrBody(CancellationToken cancellationToken)
        {
            TextSpan span = TextSpan.FromBounds(node.GetFirstHeaderToken().SpanStart, node.Span.End);

            return span.IsMultiline(node.SyntaxTree, cancellationToken);
        }

        /// <summary>
        /// Checks whether any constraint's <c>where</c> keyword starts on a different line from its preceding code token.
        /// Comments between those tokens do not hide an authored constraint-section break.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// // true:
        /// class C
        /// {
        ///     void M<T>()
        ///         where T : class { }
        /// }
        /// // false:
        /// class C
        /// {
        ///     void M<T>() where T : class { }
        /// }
        /// ]]></code>
        /// </example>
        internal bool HasExpandedConstraintSection(CancellationToken cancellationToken) =>
            node.ConstraintClauses.Any(
                clause =>
                    !clause.WhereKeyword
                        .GetPreviousToken()
                        .Span
                        .ConnectsOnTheSameLineWith(
                            clause.WhereKeyword.Span,
                            node.SyntaxTree,
                            cancellationToken
                        )
            );

        /// <summary>
        /// Joins an eligible parameter opener, normalizes direct header boundaries, and places constraints as one section.
        /// Preserves component interiors and inline spacing; does not format parameter-list interiors or move the body.
        /// </summary>
        /// <remarks>
        /// Ordinary continuations use <paramref name="indentCount"/> plus one. Constraint expansion follows
        /// authored breaks, preceding header shape, clause count, or <paramref name="expandForWidth"/>.
        /// </remarks>
        /// <example>
        /// Four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public
        /// static void M() { }
        /// }
        /// // After (Changed = true; body placement is a separate operation):
        /// class C
        /// {
        ///     public
        ///         static void M() { }
        /// }
        /// </code>
        /// </example>
        internal (MethodDeclarationSyntax Node, bool Changed) ReformatHeader(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken,
            bool expandForWidth = false
        )
        {
            // Joining can remove the only multiline header trigger. Classify the updated snapshot,
            // and let the rewriter resolve parameter indentation after attachment has settled.
            (node, bool openerJoined) = node.JoinParameterList(cancellationToken);

            bool headerStartChanged = false;
            SyntaxToken firstHeader = node.GetFirstHeaderToken();

            if (node.AttributeLists.Count > 0 && firstHeader.IsLeading(cancellationToken))
            {
                // Declaration-leading trivia belongs to the attributes. Correct a separately
                // placed header token without altering attribute placement or exterior gaps.
                (SyntaxTriviaList leadingTrivia, bool leadingChanged) =
                    firstHeader.ReformatLeadingTrivia(options, indentCount, newLine, cancellationToken);

                if (leadingChanged)
                {
                    node = node.ReplaceToken(firstHeader, firstHeader.WithLeadingTrivia(leadingTrivia));
                    headerStartChanged = true;
                }
            }

            List<SyntaxNodeOrToken> components = [.. node.Modifiers, node.ReturnType];

            if (node.ExplicitInterfaceSpecifier is not null)
            {
                components.Add(node.ExplicitInterfaceSpecifier);
            }

            components.Add(node.Identifier);

            if (node.TypeParameterList is not null)
            {
                components.Add(node.TypeParameterList);
            }

            components.Add(node.ParameterList);

            (MethodDeclarationSyntax newNode, bool changed) =
                ReformatHeaderBoundaries(
                    node,
                    components,
                    options,
                    indentCount + 1,
                    newLineRequired: false,
                    newLine,
                    cancellationToken
                );

            node = newNode;
            changed |= headerStartChanged || openerJoined;

            if (node.ConstraintClauses.Count == 0)
            {
                return (node, changed);
            }

            // Normalize the preceding header first: introduced comment breaks also require expansion.
            // Every clause shares the name's continuation baseline; interiors remain delegated.
            SyntaxToken name = node.ExplicitInterfaceSpecifier?.GetFirstToken() ?? node.Identifier;
            bool continuedName =
                !node.GetFirstHeaderToken().Span.ConnectsOnTheSameLineWith(name.Span, node.SyntaxTree, cancellationToken);

            bool expandConstraints =
                expandForWidth
                || node.ConstraintClauses.Count > 2
                || TextSpan.FromBounds(node.GetFirstHeaderToken().SpanStart, node.ParameterList.Span.End)
                    .IsMultiline(node.SyntaxTree, cancellationToken)
                || node.HasExpandedConstraintSection(cancellationToken);

            components = [node.ParameterList, .. node.ConstraintClauses];

            (newNode, bool constraintsChanged) =
                ReformatHeaderBoundaries(
                    node,
                    components,
                    options,
                    indentCount + (continuedName ? 2u : 1u),
                    expandConstraints,
                    newLine,
                    cancellationToken
                );

            return (newNode, changed || constraintsChanged);
        }

        /// <summary>
        /// Joins a whitespace-separated parameter opener to the name or type-parameter list without changing child interiors.
        /// Comments and directives preserve detachment; already-inline spacing is retained.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// interface I
        /// {
        ///     void M
        ///         ();
        /// }
        /// // After (Changed = true):
        /// interface I
        /// {
        ///     void M();
        /// }
        /// // Before:
        /// interface I
        /// {
        ///     void N /* keep */
        ///         ();
        /// }
        /// // After (unchanged, Changed = false):
        /// interface I
        /// {
        ///     void N /* keep */
        ///         ();
        /// }
        /// </code>
        /// </example>
        private (MethodDeclarationSyntax Node, bool Changed) JoinParameterList(CancellationToken cancellationToken)
        {
            SyntaxToken precedingToken = node.TypeParameterList?.GetLastToken() ?? node.Identifier;
            (SyntaxTriviaList trailingTrivia, SyntaxTriviaList leadingTrivia, bool changed) =
                precedingToken.JoinBoundaryTrivia(node.ParameterList, default, cancellationToken);

            return changed
                ? (
                    node.ReplaceToken(precedingToken, precedingToken.WithTrailingTrivia(trailingTrivia))
                        .WithParameterList(node.ParameterList.WithLeadingTrivia(leadingTrivia)),
                    true
                )
                : (node, false);
        }

        /// <summary>
        /// Breaks before the method-name component at one level beyond the method baseline.
        /// An explicit-interface specifier moves with the name; return-type and attached-list interiors remain unchanged.
        /// </summary>
        /// <example>
        /// Four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public void M() { }
        /// }
        /// // After applying this operation alone (Changed = true):
        /// class C
        /// {
        ///     public void
        ///         M() { }
        /// }
        /// </code>
        /// </example>
        internal (MethodDeclarationSyntax Node, bool Changed) ReformatNamePlacement(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            ReformatHeaderBoundaries(
                node,
                [node.ReturnType, node.ExplicitInterfaceSpecifier?.AsSyntaxNodeOrToken() ?? node.Identifier],
                options,
                indentCount + 1,
                newLineRequired: true,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Breaks between the final modifier and the return type at header-continuation indentation.
        /// Returns the original method with <c>Changed = false</c> when no modifier precedes the type.
        /// </summary>
        /// <example>
        /// Four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     public static void M() { }
        /// }
        /// // After applying this operation alone (Changed = true):
        /// class C
        /// {
        ///     public static
        ///         void M() { }
        /// }
        /// </code>
        /// </example>
        internal (MethodDeclarationSyntax Node, bool Changed) ReformatReturnTypePlacement(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.Modifiers.Count == 0
                ? (node, false)
                : ReformatHeaderBoundaries(
                    node,
                    [node.Modifiers.Last(), node.ReturnType],
                    options,
                    indentCount + 1,
                    newLineRequired: true,
                    newLine,
                    cancellationToken
                );

        /// <summary>
        /// Applies only the header's trailing-trivia side of the boundary before an existing block body.
        /// Block-leading indentation and block internals are applied separately by block operations.
        /// </summary>
        /// <example>
        /// With <c>newLineRequired = true</c> and LF, before the block applies its leading-trivia side:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M() { }
        /// }
        /// // After this header-only operation (Changed = true):
        /// class C
        /// {
        ///     void M()
        /// { }
        /// }
        /// </code>
        /// </example>
        internal (MethodDeclarationSyntax Node, bool Changed) ReformatBodyPlacement(
            FormattingOptions options,
            uint indentCount,
            bool newLineRequired,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            BlockSyntax body = node.Body ?? throw new InvalidOperationException();
            SyntaxNode header = node.GetLastHeaderSyntaxNode();

            (SyntaxTriviaList trailingTrivia, bool changed, _, _) =
                header.GetLastToken().ReformatBoundaryTrivia(
                    body,
                    BoundaryLayout.Structural(indentCount: indentCount, breakRequired: newLineRequired),
                    options,
                    newLine,
                    cancellationToken
                );

            return changed
                ? (node.ReplaceNode(header, header.WithTrailingTrivia(trailingTrivia)), true)
                : (node, false);
        }

        /// <summary>
        /// Applies only the header's trailing-trivia side of the boundary before an existing arrow clause.
        /// The clause separately applies its leading indentation and arrow/expression boundary.
        /// </summary>
        /// <example>
        /// With <c>newLineRequired = true</c> and LF, before clause-leading indentation is applied:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     int M() =&gt; 0;
        /// }
        /// // After this header-only operation (Changed = true):
        /// class C
        /// {
        ///     int M()
        /// =&gt; 0;
        /// }
        /// </code>
        /// </example>
        internal (MethodDeclarationSyntax Node, bool Changed) ReformatExpressionBodyPlacement(
            FormattingOptions options,
            uint indentCount,
            bool newLineRequired,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            ArrowExpressionClauseSyntax body = node.ExpressionBody ?? throw new InvalidOperationException();
            SyntaxToken headerToken = node.GetLastHeaderSyntaxNode().GetLastToken();

            (SyntaxTriviaList trailingTrivia, bool changed, _, _) =
                headerToken.ReformatBoundaryTrivia(
                    body,
                    BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: newLineRequired),
                    options,
                    newLine,
                    cancellationToken
                );

            // The host changes only its header edge; the clause applies its own leading-trivia result.
            return changed
                ? (node.ReplaceToken(headerToken, headerToken.WithTrailingTrivia(trailingTrivia)), true)
                : (node, false);
        }

        /// <summary>
        /// Normalizes the boundary from an expression body or a bodyless method's final header part to its semicolon.
        /// Keeps a standalone semicolon at the method baseline; preserves inline placement, child interiors, and trailing trivia.
        /// </summary>
        /// <example>
        /// Four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     int M() =&gt; 0
        ///
        ///         ;
        /// }
        /// // After (Changed = true):
        /// class C
        /// {
        ///     int M() =&gt; 0
        ///     ;
        /// }
        /// </code>
        /// The same baseline applies after a bodyless method's final header part:
        /// <code>
        /// // Before:
        /// abstract class C
        /// {
        ///     public abstract int M()
        ///
        ///         ;
        /// }
        /// // After (Changed = true):
        /// abstract class C
        /// {
        ///     public abstract int M()
        ///     ;
        /// }
        /// </code>
        /// </example>
        internal (MethodDeclarationSyntax Node, bool Changed) ReformatSemicolonBoundary(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken precedingToken =
                node.ExpressionBody?.GetLastToken() ?? node.GetLastHeaderSyntaxNode().GetLastToken();

            (SyntaxTriviaList trailingTrivia, bool trailingChanged, SyntaxTriviaList leadingTrivia, bool leadingChanged) =
                precedingToken.ReformatBoundaryTrivia(
                    node.SemicolonToken,
                    // A standalone terminator closes the method at its header baseline.
                    BoundaryLayout.Attached(indentCount: indentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            // Both edges belong to the method. Only the preceding child's exterior trivia is replaced;
            // its interior and the semicolon's trailing comments keep their authored layout.
            if (trailingChanged)
            {
                node = node.ReplaceToken(precedingToken, precedingToken.WithTrailingTrivia(trailingTrivia));
            }

            if (leadingChanged)
            {
                node = node.WithSemicolonToken(node.SemicolonToken.WithLeadingTrivia(leadingTrivia));
            }

            return (node, trailingChanged || leadingChanged);
        }

        /// <summary>
        /// Returns the final individual type-parameter constraint, or the parameter list when no constraint exists.
        /// Its last token supplies the boundary before the method body or bodyless terminator; it is not the entire constraint clause.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// // Input method: void M<T>() where T : class, new() { }
        /// // Result: the new() constraint node.
        /// // Input method: void M(int value) { }
        /// // Result: the (int value) parameter-list node.
        /// ]]></code>
        /// </example>
        internal SyntaxNode GetLastHeaderSyntaxNode()
        {
            TypeParameterConstraintClauseSyntax? lastConstraintClause = node.ConstraintClauses.LastOrDefault();
            TypeParameterConstraintSyntax? lastConstraint = lastConstraintClause?.Constraints.LastOrDefault();

            if (lastConstraint is not null)
            {
                return lastConstraint;
            }

            return node.ParameterList;
        }
    }

    /// <summary>
    /// Normalizes method-owned header boundaries and applies both trivia results,
    /// leaving component interiors unchanged.
    /// </summary>
    /// <remarks>
    /// Components must be adjacent, in source order, and belong to the same node snapshot.
    /// Each boundary delegates to <c>ReformatBoundaryTrivia</c> with the same indentation
    /// and line-placement requirement. Unlike that single-boundary operation, this helper
    /// collects and applies both sides, merging edits to tokens shared by two boundaries.
    /// </remarks>
    /// <example>
    /// With components [public, static, void], four-space indentation, indentCount 2,
    /// and newLineRequired false, authored breaks remain while gaps and indentation normalize:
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
    /// </example>
    private static (MethodDeclarationSyntax Node, bool Changed) ReformatHeaderBoundaries(
        MethodDeclarationSyntax node,
        IReadOnlyList<SyntaxNodeOrToken> components,
        FormattingOptions options,
        uint indentCount,
        bool newLineRequired,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    )
    {
        Dictionary<SyntaxToken, SyntaxToken> replacements = [];

        for (int index = 1; index < components.Count; index++)
        {
            SyntaxNodeOrToken previous = components[index - 1];
            SyntaxNodeOrToken following = components[index];
            SyntaxToken previousToken = previous.IsToken ? previous.AsToken() : previous.AsNode()!.GetLastToken();
            SyntaxToken followingToken = following.IsToken ? following.AsToken() : following.AsNode()!.GetFirstToken();

            (SyntaxTriviaList trailingTrivia, bool trailingChanged, SyntaxTriviaList leadingTrivia, bool leadingChanged) =
                previousToken.ReformatBoundaryTrivia(
                    following,
                    BoundaryLayout.Structural(indentCount: indentCount, breakRequired: newLineRequired),
                    options,
                    newLine,
                    cancellationToken
                );

            // All scans use original source positions; merge both edits when a modifier/name token
            // participates in two boundaries. Only child-edge tokens are replaced, never interiors.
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

        return replacements.Count > 0
            ? (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true)
            : (node, false);
    }
}
