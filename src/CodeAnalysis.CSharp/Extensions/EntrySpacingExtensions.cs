using System.Collections.Generic;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class EntrySpacingExtensions
{
    /// <summary>
    /// Adds minimum section/member gaps between the supplied adjacent direct entries after own-line placement.
    /// Imports remain grouped; classes and multiline members require blank lines. Larger gaps, child interiors,
    /// comment attachment, directives and disabled text are preserved by shared boundary handling.
    /// A supplied preceding token also requires a gap before the first entry (for a file-scoped header).
    /// </summary>
    /// <example>
    /// With entries [using System, class A, class B] and default options:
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
    internal static (TNode Node, bool Changed) ReformatSectionGaps<TNode>(
        this TNode node,
        IEnumerable<SyntaxNode> entries,
        IReadOnlyList<bool> entriesStayMultiline,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken,
        SyntaxToken preceding = default
    )
        where TNode : SyntaxNode
    {
        Dictionary<SyntaxToken, SyntaxToken> replacements = [];
        SyntaxNode? previous = null;
        int index = -1;

        foreach (SyntaxNode entry in entries)
        {
            cancellationToken.ThrowIfCancellationRequested();

            index++;

            SyntaxToken last = previous?.GetLastToken() ?? preceding;

            if (last.RawKind != 0 && (previous is null || RequiresGap(previous, entry, entriesStayMultiline[index - 1], entriesStayMultiline[index])))
            {
                SyntaxToken first = entry.GetFirstToken();

                (SyntaxTriviaList trailing, SyntaxTriviaList leading) =
                    last.EnsureBoundaryBlankLines(first, newLine, cancellationToken);

                if (trailing.Count != last.TrailingTrivia.Count)
                {
                    SyntaxToken replacement =
                        replacements.TryGetValue(last, out SyntaxToken existing) ? existing : last;

                    replacements[last] = replacement.WithTrailingTrivia(trailing);
                }

                if (leading.Count != first.LeadingTrivia.Count)
                {
                    SyntaxToken replacement =
                        replacements.TryGetValue(first, out SyntaxToken existing) ? existing : first;

                    replacements[first] = replacement.WithLeadingTrivia(leading);
                }
            }

            previous = entry;
        }

        return replacements.Count == 0
            ? (node, false)
            : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
    }

    /// <summary>
    /// Distinguishes section separation from member spacing using only the two supplied direct entries and
    /// whether each stays multiline (<c>StaysMultiline</c>), so a break an entry's owners will join does not count.
    /// Multiline imports and root attributes stay grouped; exterior trivia does not make an entry multiline.
    /// </summary>
    /// <example>
    /// For successive entries in a container:
    /// using A / using B returns false; using B / struct S returns true;
    /// compact struct S / compact struct T returns false; struct T / class C returns true;
    /// single-line case 1: break; / case 2: break; returns false; a multiline switch section beside either returns true.
    /// </example>
    private static bool RequiresGap(SyntaxNode previous, SyntaxNode following, bool previousMultiline, bool followingMultiline) =>
        (previous, following) switch
        {
            (ExternAliasDirectiveSyntax, ExternAliasDirectiveSyntax) => false,
            (UsingDirectiveSyntax, UsingDirectiveSyntax) => false,
            (SwitchSectionSyntax, SwitchSectionSyntax) =>
                previousMultiline
                || followingMultiline,
            (AttributeListSyntax, AttributeListSyntax) => false,
            (MemberDeclarationSyntax, MemberDeclarationSyntax) =>
                previous is ClassDeclarationSyntax
                || following is ClassDeclarationSyntax
                || previousMultiline
                || followingMultiline,
            _ => true
        };
}
