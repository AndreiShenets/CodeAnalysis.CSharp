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
/// inside a region where <c>#pragma warning</c> disables ASCA0001. The rewriter returns a frozen node without
/// visiting it, and shared gap operations keep the gaps on both sides of it.
/// </summary>
internal static class FrozenSyntax
{
    private const string FrozenKind = "AndreiShenets.CodeAnalysis.CSharp.Frozen";
    private const string FrozenEdgeKind = "AndreiShenets.CodeAnalysis.CSharp.FrozenEdge";

    /// <summary>
    /// Annotates the frozen nodes of a root and their first and last tokens. Positions are unchanged, so the
    /// semantic model of the root's original tree still locates its errors.
    /// </summary>
    /// <example>
    /// <code>
    /// #pragma warning disable ASCA0001
    /// class A { }                      // frozen: inside the disabled region
    /// #pragma warning restore ASCA0001
    /// class B { object M(int[] a) => a[ ..  .. ]; }   // the inner .. is frozen: CS0029 is reported on it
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

        foreach (TextSpan region in root.GetSuppressedRegions(cancellationToken))
        {
            foreach (SyntaxNode node in root.DescendantNodes(node => !region.Contains(node.Span)))
            {
                if (!node.Span.IsEmpty && region.Contains(node.Span))
                {
                    frozen.Add(node);
                }
            }
        }

        if (frozen.Count == 0)
        {
            return root;
        }

        SyntaxNode annotated =
            root.ReplaceNodes(
                frozen,
                static (_, rewritten) => rewritten.WithAdditionalAnnotations(new SyntaxAnnotation(FrozenKind))
            );

        IEnumerable<SyntaxToken> edges =
            annotated.GetAnnotatedNodes(FrozenKind)
                .SelectMany(static node => new[] { node.GetFirstToken(), node.GetLastToken() })
                .Distinct();

        return annotated.ReplaceTokens(
            edges,
            static (_, rewritten) => rewritten.WithAdditionalAnnotations(new SyntaxAnnotation(FrozenEdgeKind))
        );
    }

    /// <summary>Tests whether this node is kept as written.</summary>
    internal static bool IsFrozen(this SyntaxNode node) => node.HasAnnotations(FrozenKind);

    /// <summary>
    /// Tests whether the gap between two adjacent tokens borders a frozen node, so it stays as written.
    /// </summary>
    /// <example>In <c>a[ ..  .. ]</c> with the inner <c>..</c> frozen, the gap before it and the gap after it:
    /// true; the gap after <c>[</c>: false.</example>
    internal static bool IsFrozenGap(this SyntaxToken left, SyntaxToken right) =>
        left.HasAnnotations(FrozenEdgeKind) || right.HasAnnotations(FrozenEdgeKind);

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
            && first.Parent?.AncestorsAndSelf().Any(static node => node.IsFrozen()) == true
        )
        {
            first = first.GetNextToken();
        }

        return first.RawKind != 0 && first.SpanStart < owner.Span.End
            ? TextSpan.FromBounds(first.SpanStart, owner.Span.End)
            : owner.Span;
    }

    /// <summary>
    /// Returns the regions where <c>#pragma warning disable</c> without codes or with ASCA0001 is in effect, from
    /// the end of the disabling directive to the start of the restoring one, or to the end of the file.
    /// </summary>
    /// <example>For <c>#pragma warning disable ASCA0001</c> / <c>class A { }</c> /
    /// <c>#pragma warning restore ASCA0001</c>: the span of <c>class A { }</c> and its line break.</example>
    private static List<TextSpan> GetSuppressedRegions(this SyntaxNode root, CancellationToken cancellationToken)
    {
        List<TextSpan> regions = [];
        int? start = null;

        foreach (SyntaxTrivia trivia in root.DescendantTrivia())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (trivia.GetStructure() is not PragmaWarningDirectiveTriviaSyntax { IsActive: true } pragma
                || !(
                    pragma.ErrorCodes.Count == 0
                    || pragma.ErrorCodes.Any(
                        static code => code is IdentifierNameSyntax
                        {
                            Identifier.ValueText: var id
                        } && id == DiagnosticRules.StructurallyHonestLayout.Id
                    )
                )
            )
            {
                continue;
            }

            if (pragma.DisableOrRestoreKeyword.IsKind(SyntaxKind.DisableKeyword))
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
}
