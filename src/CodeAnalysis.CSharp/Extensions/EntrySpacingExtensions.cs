using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class EntrySpacingExtensions
{
    /// <summary>
    /// Adds minimum section/member gaps between the supplied adjacent direct entries after own-line placement,
    /// reading multiline predictions lazily on the corresponding registered <paramref name="originalEntries"/>.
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
    internal static (TNode Node, bool Changed) ReformatSectionGaps<TNode, TEntry>(
        this TNode node,
        SyntaxList<TEntry> entries,
        SyntaxList<TEntry> originalEntries,
        FormattingOptions options,
        StructuralHonestyIndentationWalker indentationWalker,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken,
        SyntaxToken preceding = default
    )
        where TNode : SyntaxNode
        where TEntry : SyntaxNode
    {
        Dictionary<SyntaxToken, SyntaxToken>? replacements = null;
        SyntaxNode? previous = null;
        SyntaxNode? previousOriginal = null;
        bool? previousMultiline = null;

        for (int index = 0; index < entries.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            TEntry entry = entries[index];
            TEntry originalEntry = originalEntries[index];
            bool? currentMultiline = null;

            ApplySectionGap(
                previous,
                entry,
                previousOriginal,
                originalEntry,
                ref previousMultiline,
                ref currentMultiline,
                preceding,
                options,
                indentationWalker,
                newLine,
                cancellationToken,
                ref replacements
            );

            previous = entry;
            previousOriginal = originalEntry;
            previousMultiline = currentMultiline;
        }

        return replacements is null
            ? (node, false)
            : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
    }

    /// <inheritdoc cref="ReformatSectionGaps{TNode, TEntry}"/>
    internal static (TNode Node, bool Changed) ReformatSectionGaps<TNode>(
        this TNode node,
        IEnumerable<SyntaxNode> entries,
        IEnumerable<SyntaxNode> originalEntries,
        FormattingOptions options,
        StructuralHonestyIndentationWalker indentationWalker,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken,
        SyntaxToken preceding = default
    )
        where TNode : SyntaxNode
    {
        Dictionary<SyntaxToken, SyntaxToken>? replacements = null;
        SyntaxNode? previous = null;
        SyntaxNode? previousOriginal = null;
        bool? previousMultiline = null;

        using IEnumerator<SyntaxNode> originalEnumerator = originalEntries.GetEnumerator();

        foreach (SyntaxNode entry in entries)
        {
            cancellationToken.ThrowIfCancellationRequested();

            originalEnumerator.MoveNext();
            SyntaxNode originalEntry = originalEnumerator.Current;
            bool? currentMultiline = null;

            ApplySectionGap(
                previous,
                entry,
                previousOriginal,
                originalEntry,
                ref previousMultiline,
                ref currentMultiline,
                preceding,
                options,
                indentationWalker,
                newLine,
                cancellationToken,
                ref replacements
            );

            previous = entry;
            previousOriginal = originalEntry;
            previousMultiline = currentMultiline;
        }

        return replacements is null
            ? (node, false)
            : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
    }

    /// <summary>Records any blank-line insertion required before <paramref name="entry"/>.</summary>
    private static void ApplySectionGap(
        SyntaxNode? previous,
        SyntaxNode entry,
        SyntaxNode? previousOriginal,
        SyntaxNode originalEntry,
        ref bool? previousMultiline,
        ref bool? currentMultiline,
        SyntaxToken preceding,
        FormattingOptions options,
        StructuralHonestyIndentationWalker indentationWalker,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken,
        ref Dictionary<SyntaxToken, SyntaxToken>? replacements
    )
    {
        SyntaxToken last = previous?.GetLastToken() ?? preceding;

        if (last.RawKind == 0
            || (
                previous is not null
                && !RequiresGap(
                    previous,
                    entry,
                    previousOriginal!,
                    originalEntry,
                    ref previousMultiline,
                    ref currentMultiline,
                    options,
                    indentationWalker,
                    cancellationToken
                )
            )
        )
        {
            return;
        }

        SyntaxToken first = entry.GetFirstToken();

        (SyntaxTriviaList trailing, SyntaxTriviaList leading) =
            last.EnsureBoundaryBlankLines(first, newLine, cancellationToken);

        if (trailing.Count != last.TrailingTrivia.Count)
        {
            replacements ??= [];

            SyntaxToken replacement =
                replacements.TryGetValue(last, out SyntaxToken existing) ? existing : last;

            replacements[last] = replacement.WithTrailingTrivia(trailing);
        }

        if (leading.Count != first.LeadingTrivia.Count)
        {
            replacements ??= [];

            SyntaxToken replacement =
                replacements.TryGetValue(first, out SyntaxToken existing) ? existing : first;

            replacements[first] = replacement.WithLeadingTrivia(leading);
        }
    }

    /// <summary>
    /// Distinguishes section separation from member spacing using only the two supplied direct entries and
    /// lazy <c>StaysMultiline</c> checks on their registered originals, so a break an entry's owners will join
    /// does not count. Multiline imports and root attributes stay grouped; exterior trivia does not make an
    /// entry multiline.
    /// </summary>
    /// <example>
    /// For successive entries in a container:
    /// using A / using B returns false; using B / struct S returns true;
    /// compact struct S / compact struct T returns false; struct T / class C returns true;
    /// single-line case 1: break; / case 2: break; returns false; a multiline switch section beside either returns true.
    /// </example>
    private static bool RequiresGap(
        SyntaxNode previous,
        SyntaxNode following,
        SyntaxNode previousOriginal,
        SyntaxNode followingOriginal,
        ref bool? previousMultiline,
        ref bool? followingMultiline,
        FormattingOptions options,
        StructuralHonestyIndentationWalker indentationWalker,
        CancellationToken cancellationToken
    ) =>
        (previous, following) switch
        {
            (ExternAliasDirectiveSyntax, ExternAliasDirectiveSyntax) => false,
            (UsingDirectiveSyntax, UsingDirectiveSyntax) => false,
            (SwitchSectionSyntax, SwitchSectionSyntax) =>
                (previousMultiline ??= previousOriginal.StaysMultiline(options, indentationWalker, cancellationToken))
                || (
                    followingMultiline
                    ??= followingOriginal.StaysMultiline(options, indentationWalker, cancellationToken)
                ),
            (AttributeListSyntax, AttributeListSyntax) => false,
            (MemberDeclarationSyntax, MemberDeclarationSyntax) =>
                previous is ClassDeclarationSyntax
                || following is ClassDeclarationSyntax
                || (previousMultiline ??= previousOriginal.StaysMultiline(options, indentationWalker, cancellationToken))
                || (
                    followingMultiline
                    ??= followingOriginal.StaysMultiline(options, indentationWalker, cancellationToken)
                ),
            _ => true
        };
}
