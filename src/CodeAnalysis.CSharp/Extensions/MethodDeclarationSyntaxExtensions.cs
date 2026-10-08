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
        internal SyntaxToken GetFirstHeaderToken() =>
            node.Modifiers.Count > 0
                ? node.Modifiers[0]
                : node.ReturnType.GetFirstToken();

        internal bool HasMultilineHeaderOrBody(CancellationToken cancellationToken)
        {
            TextSpan span = TextSpan.FromBounds(node.GetFirstHeaderToken().SpanStart, node.Span.End);

            // Nonempty nested blocks necessarily become multiline through their own formatter.
            // Settle expression-body placement first so children measure the post-host line.
            return span.IsMultiline(node.SyntaxTree, cancellationToken)
                || (node.ExpressionBody?.DescendantNodes().OfType<BlockSyntax>().Any(block => block.Statements.Count > 0) ?? false);
        }

        // A clause is separately placed even when a leading comment shares its first code line.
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

        internal (MethodDeclarationSyntax Node, bool Changed) ReformatHeader(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken,
            bool expandForWidth = false
        )
        {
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
            changed |= headerStartChanged;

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
                    options,
                    indentCount,
                    newLineRequired,
                    newLine,
                    cancellationToken
                );

            return changed
                ? (node.ReplaceNode(header, header.WithTrailingTrivia(trailingTrivia)), true)
                : (node, false);
        }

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
                    options,
                    indentCount + 1,
                    newLineRequired,
                    newLine,
                    cancellationToken
                );

            // The host changes only its header edge; the clause applies its own leading-trivia result.
            return changed
                ? (node.ReplaceToken(headerToken, headerToken.WithTrailingTrivia(trailingTrivia)), true)
                : (node, false);
        }

        internal (MethodDeclarationSyntax Node, bool Changed) ReformatSemicolonBoundary(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            ArrowExpressionClauseSyntax body = node.ExpressionBody ?? throw new InvalidOperationException();
            SyntaxToken expressionToken = body.GetLastToken();

            (SyntaxTriviaList trailingTrivia, bool trailingChanged, SyntaxTriviaList leadingTrivia, bool leadingChanged) =
                expressionToken.ReformatBoundaryTrivia(
                    node.SemicolonToken,
                    options,
                    // A standalone terminator closes the method at its header baseline.
                    indentCount,
                    newLineRequired: false,
                    newLine,
                    cancellationToken,
                    newLineAfterMultilineComment: false
                );

            // Both edges belong to the method. Only the expression's exterior trivia is replaced;
            // its interior and the semicolon's trailing comments keep their authored layout.
            if (trailingChanged)
            {
                node = node.ReplaceToken(expressionToken, expressionToken.WithTrailingTrivia(trailingTrivia));
            }

            if (leadingChanged)
            {
                node = node.WithSemicolonToken(node.SemicolonToken.WithLeadingTrivia(leadingTrivia));
            }

            return (node, trailingChanged || leadingChanged);
        }

        /// <summary>
        /// Returns either last constraint or parameter list
        /// </summary>
        /// <returns></returns>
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
                    options,
                    indentCount,
                    newLineRequired,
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
