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
    /// Adds a blank line between nonempty root sections and around classes or multiline members.
    /// Examines separation before the following entry's leading trivia group after own-line placement.
    /// Preserves larger gaps and comment order; gaps inside that group do not satisfy entry separation.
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

            if (previous is not null && RequiresGap(previous, entry, cancellationToken))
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
                        // Once the preceding line has ended, meaningful trivia begins the next
                        // entry's leading group. Its internal gaps cannot separate the entries.
                        if (firstBreak >= 0)
                        {
                            break;
                        }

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

    /// <summary>
    /// Distinguishes section separation from member spacing. Imports and root attribute lists
    /// stay grouped regardless of multiline shape; members require gaps around classes or multiline entries.
    /// Observes only the two direct entries and their spans, excluding exterior trivia.
    /// </summary>
    /// <example>
    /// <code>
    /// // Before:
    /// System.Console.WriteLine(1);
    /// System.Console.WriteLine(2);
    /// class C { }
    /// // After:
    /// System.Console.WriteLine(1);
    /// System.Console.WriteLine(2);
    ///
    /// class C { }
    /// </code>
    /// The call/call boundary requires no gap; the call/class boundary does.
    /// </example>
    private static bool RequiresGap(SyntaxNode previous, SyntaxNode following, CancellationToken cancellationToken) =>
        (previous, following) switch
        {
            (ExternAliasDirectiveSyntax, ExternAliasDirectiveSyntax) => false,
            (UsingDirectiveSyntax, UsingDirectiveSyntax) => false,
            (AttributeListSyntax, AttributeListSyntax) => false,
            (MemberDeclarationSyntax, MemberDeclarationSyntax) =>
                previous is ClassDeclarationSyntax
                || following is ClassDeclarationSyntax
                || previous.HasMultilineSpan(cancellationToken)
                || following.HasMultilineSpan(cancellationToken),
            _ => true
        };
}
