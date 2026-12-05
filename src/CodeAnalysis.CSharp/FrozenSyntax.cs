using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp;

/// <summary>
/// Marks syntax the formatter keeps as written: the node a compile error is reported on, and the outermost nodes
/// and the tokens inside a region where <c>#pragma warning</c> disables ASCA0001. The rewriter returns a frozen
/// node without visiting it, and shared gap operations keep the gaps on both sides of a frozen node or token and
/// a gap whose trivia is inside a disabled region.
/// </summary>
internal static class FrozenSyntax
{
    private const string FrozenKind = "AndreiShenets.CodeAnalysis.CSharp.Frozen";
    private const string FrozenBeforeKind = "AndreiShenets.CodeAnalysis.CSharp.FrozenBefore";
    private const string FrozenAfterKind = "AndreiShenets.CodeAnalysis.CSharp.FrozenAfter";
    private const string FrozenTokenKind = "AndreiShenets.CodeAnalysis.CSharp.FrozenToken";

    /// <summary>
    /// Annotates the frozen nodes of a root and their first and last tokens, the tokens inside a disabled
    /// region, and the tokens whose leading or trailing trivia is partly inside one. Positions are unchanged, so
    /// the semantic model of the root's original tree still locates its errors.
    /// </summary>
    /// <example>
    /// <code>
    /// #pragma warning disable ASCA0001
    /// class A { }                      // frozen: inside the disabled region
    /// #pragma warning restore ASCA0001
    /// class B { object M(int[] a) => a[ ..  .. ]; }   // the inner .. is frozen: CS0029 is reported on it
    ///
    /// void M()
    /// #pragma warning disable ASCA0001
    ///     {                            // a frozen token: its block ends after the restore
    ///     int x = 1;                   // frozen
    /// #pragma warning restore ASCA0001
    ///     int y = 2;                   // formatted
    /// }
    /// </code></example>
    internal static SyntaxNode AnnotateFrozen(
        this SyntaxNode root,
        SemanticModel semanticModel,
        CancellationToken cancellationToken
    )
    {
        HashSet<SyntaxNode> frozen = [];

        foreach (Diagnostic diagnostic in semanticModel.GetDiagnostics(cancellationToken: cancellationToken))
        {
            if (diagnostic.Severity == DiagnosticSeverity.Error
                && diagnostic.Location.IsInSource
                && root.FullSpan.Contains(diagnostic.Location.SourceSpan)
            )
            {
                frozen.Add(root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true));
            }
        }

        HashSet<TextSpan> frozenTokens = [];
        HashSet<TextSpan> leadingGapTokens = [];
        HashSet<TextSpan> trailingGapTokens = [];

        foreach (TextSpan region in root.GetSuppressedRegions(cancellationToken))
        {
            foreach (SyntaxNode node in root.DescendantNodes(node => !region.Contains(node.Span)))
            {
                if (!node.Span.IsEmpty && region.Contains(node.Span))
                {
                    frozen.Add(node);
                }
            }

            foreach (SyntaxToken token in root.DescendantTokens(node => node.FullSpan.OverlapsWith(region)))
            {
                if (!token.Span.IsEmpty && region.Contains(token.Span))
                {
                    frozenTokens.Add(token.Span);
                    continue;
                }

                if (TextSpan.FromBounds(token.FullSpan.Start, token.SpanStart).OverlapsWith(region))
                {
                    leadingGapTokens.Add(token.Span);
                }

                if (TextSpan.FromBounds(token.Span.End, token.FullSpan.End).OverlapsWith(region))
                {
                    trailingGapTokens.Add(token.Span);
                }
            }
        }

        if (frozen.Count == 0
            && frozenTokens.Count == 0
            && leadingGapTokens.Count == 0
            && trailingGapTokens.Count == 0
        )
        {
            return root;
        }

        SyntaxNode annotated =
            root.ReplaceNodes(
                frozen,
                static (_, rewritten) => rewritten.WithAdditionalAnnotations(new SyntaxAnnotation(FrozenKind))
            );

        HashSet<SyntaxToken> beforeEdges = [];
        HashSet<SyntaxToken> afterEdges = [];

        foreach (SyntaxNode frozenNode in annotated.GetAnnotatedNodes(FrozenKind))
        {
            beforeEdges.Add(frozenNode.GetFirstToken());
            afterEdges.Add(frozenNode.GetLastToken());
        }

        // Positions are unchanged by annotation, so the spans collected above locate the same tokens.
        IEnumerable<SyntaxToken> marked =
            annotated.DescendantTokens()
                .Where(token =>
                    beforeEdges.Contains(token)
                    || afterEdges.Contains(token)
                    || frozenTokens.Contains(token.Span)
                    || leadingGapTokens.Contains(token.Span)
                    || trailingGapTokens.Contains(token.Span)
                );

        return annotated.ReplaceTokens(
            marked,
            (original, rewritten) =>
            {
                bool isFrozen = frozenTokens.Contains(original.Span);
                bool freezeBefore = isFrozen || beforeEdges.Contains(original) || leadingGapTokens.Contains(original.Span);
                bool freezeAfter = isFrozen || afterEdges.Contains(original) || trailingGapTokens.Contains(original.Span);

                List<SyntaxAnnotation> annotations = [];

                if (isFrozen)
                {
                    annotations.Add(new SyntaxAnnotation(FrozenTokenKind));
                }

                if (freezeBefore)
                {
                    annotations.Add(new SyntaxAnnotation(FrozenBeforeKind));
                }

                if (freezeAfter)
                {
                    annotations.Add(new SyntaxAnnotation(FrozenAfterKind));
                }

                return rewritten.WithAdditionalAnnotations(annotations);
            }
        );
    }

    /// <summary>Tests whether this node is kept as written.</summary>
    internal static bool IsFrozen(this SyntaxNode node) => node.HasAnnotations(FrozenKind);

    /// <summary>Tests whether this token is inside a frozen node or a disabled region, so it is kept as written.</summary>
    internal static bool IsFrozenToken(this SyntaxToken token) =>
        token.HasAnnotations(FrozenTokenKind) || token.Parent?.AncestorsAndSelf().Any(static node => node.IsFrozen()) == true;

    /// <summary>
    /// Tests whether the gap between two adjacent tokens borders a frozen node or disabled region, so it stays as written.
    /// </summary>
    /// <example>In <c>a[ ..  .. ]</c> with the inner <c>..</c> frozen, the gap before it and the gap after it:
    /// true; the gap after <c>[</c>: false.</example>
    internal static bool IsFrozenGap(this SyntaxToken left, SyntaxToken right) =>
        left.HasAnnotations(FrozenAfterKind) || right.HasAnnotations(FrozenBeforeKind);

    /// <summary>
    /// Returns the index of the last active <c>#pragma warning restore</c> for ASCA0001 (or all warnings) in
    /// <paramref name="triviaList"/>, or <c>-1</c> when none is present.
    /// </summary>
    internal static int GetLastPragmaRestoreIndex(this SyntaxTriviaList triviaList)
    {
        for (int index = triviaList.Count - 1; index >= 0; index--)
        {
            if (IsActivePragmaWarningForRule(triviaList[index], out bool isDisable) && !isDisable)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>
    /// Returns the index of the first active <c>#pragma warning disable</c> for ASCA0001 (or all warnings) in
    /// <paramref name="triviaList"/>, or <c>-1</c> when none is present.
    /// </summary>
    /// <example>For the leading trivia <c>"\n#pragma warning disable ASCA0001\n"</c> of a class: 1.</example>
    internal static int GetFirstPragmaDisableIndex(this SyntaxTriviaList triviaList)
    {
        for (int index = 0; index < triviaList.Count; index++)
        {
            if (IsActivePragmaWarningForRule(triviaList[index], out bool isDisable) && isDisable)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>
    /// Returns the span a diagnostic for this owner reports: the owner's span, starting at its first token outside
    /// a frozen node, so a diagnostic for code after a suppressed region is not suppressed with it.
    /// </summary>
    /// <example>For a compilation unit whose first class is suppressed, the span starts at the second
    /// class.</example>
    internal static TextSpan GetReportedSpan(this SyntaxNode owner)
    {
        SyntaxToken first = owner.GetFirstToken();

        while (first.RawKind != 0
            && first.Span.End <= owner.Span.End
            && first.IsFrozenToken()
        )
        {
            // The zero-width end-of-file token can be the first active one.
            first = first.GetNextToken(includeZeroWidth: true);
        }

        // Only end-of-file trivia may follow the region, so the span is empty at the owner's end.
        return first.RawKind != 0 && first.SpanStart <= owner.Span.End
            ? TextSpan.FromBounds(first.SpanStart, owner.Span.End)
            : owner.Span;
    }

    /// <summary>
    /// Returns the regions where <c>#pragma warning disable</c> without codes or with ASCA0001 is in effect, from
    /// the end of the disabling directive to the start of the restoring one, or to the end of the file.
    /// </summary>
    /// <example>For <c>#pragma warning disable ASCA0001</c> / <c>class A { }</c> /
    /// <c>#pragma warning restore ASCA0001</c>: the span of <c>class A { }</c> and its line break.</example>
    internal static List<TextSpan> GetSuppressedRegions(this SyntaxNode root, CancellationToken cancellationToken)
    {
        List<TextSpan> regions = [];
        int? start = null;

        foreach (SyntaxTrivia trivia in root.DescendantTrivia())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!IsActivePragmaWarningForRule(trivia, out bool isDisable))
            {
                continue;
            }

            if (isDisable)
            {
                start ??= trivia.FullSpan.End;
            }
            else if (start is { } regionStart)
            {
                regions.Add(TextSpan.FromBounds(regionStart, trivia.FullSpan.Start));
                start = null;
            }
        }

        if (start is { } openStart)
        {
            regions.Add(TextSpan.FromBounds(openStart, root.FullSpan.End));
        }

        return regions;
    }

    private static bool IsActivePragmaWarningForRule(SyntaxTrivia trivia, out bool isDisable)
    {
        if (trivia.GetStructure() is PragmaWarningDirectiveTriviaSyntax { IsActive: true } pragma
            && (
                pragma.ErrorCodes.Count == 0
                || pragma.ErrorCodes.Any(
                    static code =>
                        code is IdentifierNameSyntax { Identifier.ValueText: var id }
                        && id == DiagnosticRules.StructurallyHonestLayout.Id
                )
            )
        )
        {
            isDisable = pragma.DisableOrRestoreKeyword.IsKind(SyntaxKind.DisableKeyword);
            return true;
        }

        isDisable = false;
        return false;
    }
}
