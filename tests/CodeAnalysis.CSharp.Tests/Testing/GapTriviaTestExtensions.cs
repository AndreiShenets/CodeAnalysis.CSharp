using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

/// <summary>
/// Runs single-gap <see cref="GapTrivia"/> operations on a part of a parsed tree: each call builds a fresh gap table
/// over the part's root, so the result reflects the authored text only.
/// </summary>
internal static class GapTriviaTestExtensions
{
    extension(SyntaxNodeOrToken part)
    {
        /// <summary>Reindents the part's leading trivia: comments and code at <paramref name="indentCount"/>.</summary>
        internal (SyntaxTriviaList Trivia, bool Changed) ReformatLeadingTrivia(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            part.ReformatLeadingTrivia(options, indentCount, indentCount, newLine, cancellationToken);

        /// <summary>
        /// Reindents the part's leading trivia: standalone comments at <paramref name="indentCount"/>, the part
        /// itself at <paramref name="lastIndentCount"/>.
        /// </summary>
        internal (SyntaxTriviaList Trivia, bool Changed) ReformatLeadingTrivia(
            FormattingOptions options,
            uint indentCount,
            uint lastIndentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            part.ReformatLeadingTrivia(
                options.GetIndentation(indentCount),
                options.GetIndentation(lastIndentCount),
                options.IndentStyle,
                options.IndentSize,
                newLine,
                cancellationToken
            );

        internal (SyntaxTriviaList Trivia, bool Changed) ReformatLeadingTrivia(
            string expectedIndentation,
            IndentStyle indentStyle,
            uint indentSize,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            part.ReformatLeadingTrivia(
                expectedIndentation,
                expectedIndentation,
                indentStyle,
                indentSize,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Reindents the part's leading trivia: standalone comments at <paramref name="expectedIndentation"/>, the
        /// part itself at <paramref name="expectedLastIndentation"/>.
        /// </summary>
        internal (SyntaxTriviaList Trivia, bool Changed) ReformatLeadingTrivia(
            string expectedIndentation,
            string expectedLastIndentation,
            IndentStyle indentStyle,
            uint indentSize,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            GapTable gaps = CreateGaps(part.SyntaxTree!, cancellationToken);
            int index = gaps.IndexOf(FirstToken(part));
            SyntaxTriviaList original = gaps.GetLeading(index);

            SyntaxTriviaList trivia =
                GapTrivia.ReformatLeadingTrivia(
                    gaps,
                    index,
                    expectedIndentation,
                    expectedLastIndentation,
                    indentStyle,
                    indentSize,
                    newLine,
                    cancellationToken
                );

            return (trivia, trivia.ToFullString() != original.ToFullString());
        }
    }

    extension(SyntaxNode node)
    {
        internal (SyntaxTriviaList Trivia, bool Changed) ReformatLeadingTrivia(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.AsSyntaxNodeOrToken().ReformatLeadingTrivia(options, indentCount, newLine, cancellationToken);

        internal (SyntaxTriviaList Trivia, bool Changed) ReformatLeadingTrivia(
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

    extension(SyntaxToken previous)
    {
        internal (SyntaxTriviaList Trivia, bool Changed) ReformatLeadingTrivia(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            previous.AsSyntaxNodeOrToken().ReformatLeadingTrivia(options, indentCount, newLine, cancellationToken);

        internal (SyntaxTriviaList Trivia, bool Changed) ReformatLeadingTrivia(
            FormattingOptions options,
            uint indentCount,
            uint lastIndentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            previous.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    options,
                    indentCount,
                    lastIndentCount,
                    newLine,
                    cancellationToken
                );

        /// <summary>
        /// Reformats the gap before <paramref name="following"/> for <paramref name="layout"/>. A default
        /// <paramref name="previous"/> token is the file's leading gap.
        /// </summary>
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
            GapTable gaps = CreateGaps(following.SyntaxTree!, cancellationToken);
            int index = gaps.IndexOf(FirstToken(following));
            SyntaxTriviaList trailing = gaps.GetGapTrailing(index);
            SyntaxTriviaList leading = gaps.GetLeading(index);

            (SyntaxTriviaList newTrailing, SyntaxTriviaList newLeading) =
                GapTrivia.ReformatBoundary(
                    gaps,
                    index,
                    layout,
                    options,
                    newLine,
                    cancellationToken
                );

            return (
                newTrailing,
                newTrailing.ToFullString() != trailing.ToFullString(),
                newLeading,
                newLeading.ToFullString() != leading.ToFullString()
            );
        }

        /// <summary>Separates the gap before <paramref name="following"/> with one blank line.</summary>
        internal (SyntaxTriviaList Trailing, SyntaxTriviaList Leading) EnsureBoundaryBlankLines(
            SyntaxToken following,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            GapTable gaps = CreateGaps(following.SyntaxTree!, cancellationToken);
            int index = gaps.IndexOf(following);

            return GapTrivia.EnsureBlankLines(
                gaps,
                index,
                gaps.GetGapTrailing(index),
                gaps.GetLeading(index),
                newLine,
                cancellationToken
            );
        }
    }

    private static GapTable CreateGaps(SyntaxTree tree, CancellationToken cancellationToken)
    {
        SyntaxNode root = tree.GetRoot(cancellationToken);
        GapTable gaps = new(root, cancellationToken);

        FrozenRegions.Mark(gaps, root, TestSemanticModels.Create(tree), cancellationToken);

        return gaps;
    }

    private static SyntaxToken FirstToken(SyntaxNodeOrToken part) =>
        part.IsToken
            ? part.AsToken()
            : part.AsNode()!.GetFirstToken();
}
