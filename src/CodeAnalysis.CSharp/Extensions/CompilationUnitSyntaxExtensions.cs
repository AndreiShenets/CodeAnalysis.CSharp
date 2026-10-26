using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class CompilationUnitSyntaxExtensions
{
    /// <summary>
    /// Places every direct root entry at level zero, with minimum section/member gaps.
    /// Preserves larger gaps and child interiors; standalone EOF comments use the root baseline.
    /// </summary>
    /// <example>With default options, root boundaries alone change:
    /// <code>
    /// // Before:
    /// using System; class A { } class B { }
    /// // After:
    /// using System;
    ///
    /// class A { }
    ///
    /// class B { }
    /// </code></example>
    internal static (CompilationUnitSyntax Node, bool Changed) ReformatLayout(
        this CompilationUnitSyntax node,
        FormattingOptions options,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    )
    {
        // A missing preceding token represents the file edge, retaining its authored leading gaps.
        List<SyntaxNodeOrToken> parts = [default(SyntaxToken)];
        foreach (SyntaxNode entry in node.ChildNodes())
        {
            parts.Add(entry);
        }

        (CompilationUnitSyntax result, bool changed) =
            node.ReformatBoundaries(
                parts,
                BoundaryLayout.Grouped(indentCount: 0, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );

        (CompilationUnitSyntax spaced, bool gapsChanged) =
            result.ReformatSectionGaps(newLine, cancellationToken);

        SyntaxToken previous = spaced.ChildNodes().LastOrDefault()?.GetLastToken() ?? default(SyntaxToken);

        (CompilationUnitSyntax formatted, bool eofChanged) =
            spaced.ReformatBoundaries(
                [previous, spaced.EndOfFileToken],
                BoundaryLayout.FileEnd(indentCount: 0),
                options,
                newLine,
                cancellationToken
            );

        return (formatted, changed || gapsChanged || eofChanged);
    }

    /// <summary>
    /// Adds a blank line between nonempty root sections and before each subsequent member.
    /// Examines only adjacent entry trivia after own-line placement; preserves larger gaps and comment order.
    /// </summary>
    /// <example>
    /// <code>
    /// // Before:
    /// using System;
    /// class A { }
    /// class B { }
    /// // After:
    /// using System;
    ///
    /// class A { }
    ///
    /// class B { }
    /// </code>
    /// Already blank-line-separated entries remain unchanged.
    /// </example>
    private static (CompilationUnitSyntax Node, bool Changed) ReformatSectionGaps(
        this CompilationUnitSyntax node,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    )
    {
        Dictionary<SyntaxToken, SyntaxToken> replacements = [];
        SyntaxNode? previous = null;

        foreach (SyntaxNode entry in node.ChildNodes())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (previous is not null
                && (
                    entry is MemberDeclarationSyntax
                    || previous.RawKind != entry.RawKind
                )
            )
            {
                SyntaxToken last = previous.GetLastToken();
                SyntaxToken first = entry.GetFirstToken();
                SyntaxTriviaList trailing = last.TrailingTrivia;
                SyntaxTriviaList leading = first.LeadingTrivia;
                int firstBreak = -1;
                int breaks = 0;
                bool hasBlankLine = false;
                int index = 0;

                foreach (SyntaxTrivia trivia in trailing.Concat(leading))
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
                    {
                        firstBreak = firstBreak < 0 ? index : firstBreak;
                        hasBlankLine |= ++breaks >= 2;
                    }
                    else if (!trivia.IsKind(SyntaxKind.WhitespaceTrivia))
                    {
                        breaks = trivia.IsDirective ? 1 : 0;
                    }

                    index++;
                }

                if (!hasBlankLine)
                {
                    if (firstBreak >= 0 && firstBreak < trailing.Count)
                    {
                        SyntaxToken replacement =
                            replacements.TryGetValue(last, out SyntaxToken existing) ? existing : last;

                        replacements[last] = replacement.WithTrailingTrivia(trailing.Insert(firstBreak + 1, newLine));
                    }
                    else
                    {
                        SyntaxToken replacement =
                            replacements.TryGetValue(first, out SyntaxToken existing) ? existing : first;

                        int insertion = firstBreak < 0 ? 0 : firstBreak - trailing.Count + 1;
                        replacements[first] = replacement.WithLeadingTrivia(leading.Insert(insertion, newLine));
                    }
                }
            }

            previous = entry;
        }

        return replacements.Count == 0
            ? (node, false)
            : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
    }
}
