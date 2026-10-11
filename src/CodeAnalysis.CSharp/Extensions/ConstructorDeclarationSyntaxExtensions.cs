using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ConstructorDeclarationSyntaxExtensions
{
    extension(ConstructorDeclarationSyntax node)
    {
        /// <summary>Returns the header start, excluding attributes and exterior trivia.</summary>
        /// <example><code>[System.Obsolete] public C() { } // Result: public; C() { } returns C.</code></example>
        internal SyntaxToken GetFirstHeaderToken() => node.Modifiers.Count > 0 ? node.Modifiers[0] : node.Identifier;

        /// <summary>Observes declaration shape from the header start through its terminator, excluding exterior trivia.</summary>
        /// <example><code>
        /// C() { } // false
        /// C()
        /// { } // true
        /// </code></example>
        internal bool HasMultilineHeaderOrBody(CancellationToken cancellationToken) =>
            TextSpan.FromBounds(node.GetFirstHeaderToken().SpanStart, node.Span.End)
                .IsMultiline(node.SyntaxTree, cancellationToken);

        /// <summary>Returns the direct child ending the header; its exterior borders the body or terminator.</summary>
        /// <example><code>C() : base() { } // initializer; C() { } // parameter list.</code></example>
        internal SyntaxNode GetLastHeaderSyntaxNode() => (SyntaxNode?)node.Initializer ?? node.ParameterList;

        /// <summary>Separates a multiline declaration from its final attribute list without shifting descendants.</summary>
        /// <example>At level 1, the header receives four spaces:
        /// <code>
        /// // Before:
        ///     [System.Obsolete] C()
        ///     { }
        /// // After:
        ///     [System.Obsolete]
        ///     C()
        ///     { }
        /// </code></example>
        internal (ConstructorDeclarationSyntax Node, bool Changed) ReformatAttributePlacement(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.AttributeLists.Count == 0 || !node.HasMultilineHeaderOrBody(cancellationToken)
                ? (node, false)
                : ReformatBoundaries(
                    node,
                    [node.AttributeLists[node.AttributeLists.Count - 1], node.GetFirstHeaderToken()],
                    BoundaryLayout.Structural(indentCount, true),
                    options,
                    newLine,
                    cancellationToken
                );

        /// <summary>Normalizes modifier/name/opener boundaries without changing child interiors or joining code.</summary>
        /// <example>At declaration level 1 with four spaces:
        /// <code>
        /// // Before:
        /// public
        /// C() { }
        /// // After (header only):
        /// public
        ///         C() { }
        /// </code></example>
        internal (ConstructorDeclarationSyntax Node, bool Changed) ReformatHeader(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool headerChanged = false;
            SyntaxToken first = node.GetFirstHeaderToken();

            if (node.AttributeLists.Count > 0 && first.IsLeading(cancellationToken))
            {
                (SyntaxTriviaList leading, bool changed) =
                    first.ReformatLeadingTrivia(options, indentCount, newLine, cancellationToken);

                if (changed)
                {
                    node = node.ReplaceToken(first, first.WithLeadingTrivia(leading));
                    headerChanged = true;
                }
            }

            (ConstructorDeclarationSyntax result, bool boundariesChanged) =
                ReformatBoundaries(
                    node,
                    [.. node.Modifiers, node.Identifier, node.ParameterList],
                    BoundaryLayout.Structural(indentCount + 1, false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, headerChanged || boundariesChanged);
        }

        /// <summary>Applies the header side of block placement; the block applies its own leading trivia separately.</summary>
        /// <example>At level 1 with four spaces:
        /// <code>
        /// // Before:
        ///     C() { }
        /// // After (breakRequired = true):
        ///     C()
        /// { }
        /// </code></example>
        internal (ConstructorDeclarationSyntax Node, bool Changed) ReformatBodyPlacement(
            FormattingOptions options,
            uint indentCount,
            bool breakRequired,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxNode header = node.GetLastHeaderSyntaxNode();

            (SyntaxTriviaList trailing, bool changed, _, _) =
                header.GetLastToken().ReformatBoundaryTrivia(
                    node.Body,
                    BoundaryLayout.Structural(indentCount, breakRequired),
                    options,
                    newLine,
                    cancellationToken
                );

            return changed ? (node.ReplaceNode(header, header.WithTrailingTrivia(trailing)), true) : (node, false);
        }

        /// <summary>Preserves inline or standalone semicolons, correcting standalone punctuation and guarding comments at declaration level.</summary>
        /// <example>At level 1:
        /// <code>
        /// // Before:
        ///     extern C()
        ///         ;
        /// // After:
        ///     extern C()
        ///     ;
        /// </code></example>
        internal (ConstructorDeclarationSyntax Node, bool Changed) ReformatSemicolonBoundary(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            ReformatBoundaries(
                node,
                [node.ExpressionBody ?? node.GetLastHeaderSyntaxNode(), node.SemicolonToken],
                BoundaryLayout.Attached(indentCount, false),
                options,
                newLine,
                cancellationToken
            );

        /// <summary>Separates an initializer after a multiline signature or initializer, preserving an authored trailing colon.</summary>
        /// <example>At declaration level 1:
        /// <code>
        /// // Before:
        ///     public
        ///         C() : base() { }
        /// // After (initializer placement only):
        ///     public
        ///         C()
        ///         : base() { }
        /// </code></example>
        internal (ConstructorDeclarationSyntax Node, bool Changed) ReformatInitializerPlacement(
            FormattingOptions options,
            uint indentCount,
            bool expandForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.Initializer is not { } initializer)
            {
                return (node, false);
            }

            bool trailingColon =
                node.ParameterList
                    .GetLastToken()
                    .Span
                    .ConnectsOnTheSameLineWith(
                        initializer.ColonToken.Span,
                        node.SyntaxTree,
                        cancellationToken
                    )
                && !initializer.ColonToken
                    .Span
                    .ConnectsOnTheSameLineWith(
                        initializer.ThisOrBaseKeyword.Span,
                        node.SyntaxTree,
                        cancellationToken
                    );

            bool required =
                !trailingColon && (
                    expandForWidth
                    || TextSpan
                        .FromBounds(
                            node.GetFirstHeaderToken().SpanStart,
                            node.ParameterList.Span.End
                        )
                        .IsMultiline(node.SyntaxTree, cancellationToken)
                    || initializer.Span.IsMultiline(node.SyntaxTree, cancellationToken)
                );

            return ReformatBoundaries(
                node,
                [node.ParameterList, initializer],
                BoundaryLayout.Structural(indentCount + 1, required),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>Identifies either colon placement whose keyword is below the signature.</summary>
        /// <example><code>
        /// C() : base() { } // false
        /// C() :
        ///     base() { } // true; a leading colon also yields true.
        /// </code></example>
        internal bool HasSeparatedInitializer(CancellationToken cancellationToken) =>
            node.Initializer is { } initializer
            && !node.ParameterList
                .GetLastToken()
                .Span
                .ConnectsOnTheSameLineWith(
                    initializer.ThisOrBaseKeyword.Span,
                    node.SyntaxTree,
                    cancellationToken
                );

        /// <summary>Moves the name below its modifiers without detaching the parameter opener or shifting list interiors.</summary>
        /// <example>At level 1 with four spaces, applying name placement only:
        /// <code>
        /// // Before:
        ///     public C() { }
        /// // After:
        ///     public
        ///         C() { }
        /// </code>
        /// Without modifiers, <c>C() { }</c> is unchanged (<c>Changed = false</c>).</example>
        internal (ConstructorDeclarationSyntax Node, bool Changed) ReformatNamePlacement(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.Modifiers.Count == 0
                ? (node, false)
                : ReformatBoundaries(
                    node,
                    [node.Modifiers[node.Modifiers.Count - 1], node.Identifier],
                    BoundaryLayout.Structural(indentCount + 1, true),
                    options,
                    newLine,
                    cancellationToken
                );

        /// <summary>Applies the constructor's header side of clause placement; the arrow owns its leading trivia.</summary>
        /// <example>With a required break, before the clause applies its leading-trivia side:
        /// <code>
        /// // Before:
        ///     C() =&gt; System.GC.KeepAlive(this);
        /// // After:
        ///     C()
        /// =&gt; System.GC.KeepAlive(this);
        /// </code></example>
        internal (ConstructorDeclarationSyntax Node, bool Changed) ReformatExpressionBodyPlacement(
            FormattingOptions options,
            uint indentCount,
            bool breakRequired,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken header = node.GetLastHeaderSyntaxNode().GetLastToken();

            (SyntaxTriviaList trailing, bool changed, _, _) =
                header.ReformatBoundaryTrivia(
                    node.ExpressionBody,
                    BoundaryLayout.Structural(indentCount + 1, breakRequired),
                    options,
                    newLine,
                    cancellationToken
                );

            return changed
                ? (node.ReplaceToken(header, header.WithTrailingTrivia(trailing)), true)
                : (node, false);
        }
    }

    /// <summary>Applies both sides of constructor-owned adjacent boundaries against one syntax snapshot.</summary>
    /// <remarks>Only direct component edges are replaced. Shared tokens retain edits to both trivia sides.</remarks>
    /// <example>With continuation level 2 and four spaces, components [public, C], and no required break:
    /// <code>
    /// // Before:
    ///     public
    ///
    /// C() { }
    /// // After:
    ///     public
    ///         C() { }
    /// </code>
    /// Inline <c>public C()</c> is unchanged. Comments retain order through shared boundary normalization.</example>
    private static (ConstructorDeclarationSyntax Node, bool Changed) ReformatBoundaries(
        ConstructorDeclarationSyntax node,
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
            SyntaxNodeOrToken previous = components[index - 1];
            SyntaxNodeOrToken following = components[index];
            SyntaxToken last = previous.IsToken ? previous.AsToken() : previous.AsNode()!.GetLastToken();
            SyntaxToken first = following.IsToken ? following.AsToken() : following.AsNode()!.GetFirstToken();
            (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                last.ReformatBoundaryTrivia(following, layout, options, newLine, cancellationToken);

            if (trailingChanged)
            {
                SyntaxToken current = replacements.TryGetValue(last, out SyntaxToken replacement) ? replacement : last;
                replacements[last] = current.WithTrailingTrivia(trailing);
            }

            if (leadingChanged)
            {
                SyntaxToken current = replacements.TryGetValue(first, out SyntaxToken replacement) ? replacement : first;
                replacements[first] = current.WithLeadingTrivia(leading);
            }
        }

        return replacements.Count == 0
            ? (node, false)
            : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
    }
}
