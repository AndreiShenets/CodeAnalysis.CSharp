using System.Collections.Generic;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

/// <summary>
/// Marks what the formatter keeps as written, as bitsets over the gap table: the node a compile error is reported
/// on, the outermost nodes and the tokens inside a region where <c>#pragma warning</c> disables ASCA0001, and the
/// gaps bordering or inside them.
/// </summary>
/// <example>
/// <code>
/// #pragma warning disable ASCA0001
/// class A { }                      // frozen: inside the disabled region
/// #pragma warning restore ASCA0001
/// class B { object M(int[] a) => a[ ..  .. ]; }   // the inner .. is frozen: CS0029 is reported on it
/// </code></example>
internal static class FrozenRegions
{
    internal static void Mark(
        GapTable gaps,
        SyntaxNode root,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        bool includeErrorDiagnostics = true
    )
    {
        HashSet<SyntaxNode> frozen =
            includeErrorDiagnostics
                ? CollectErrorNodes(root, semanticModel, cancellationToken)
                : [];

        Mark(gaps, root, frozen, cancellationToken);
    }

    internal static HashSet<SyntaxNode> CollectErrorNodes(
        SyntaxNode root,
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
                _ = frozen.Add(root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true));
            }
        }

        return frozen;
    }

    internal static void Mark(
        GapTable gaps,
        SyntaxNode root,
        HashSet<SyntaxNode> frozen,
        CancellationToken cancellationToken
    )
    {
        List<TextSpan> suppressed = FrozenSyntax.GetSuppressedRegions(root, cancellationToken);

        if (frozen.Count == 0 && suppressed.Count == 0)
        {
            return;
        }

        bool[] frozenGaps = new bool[gaps.Count + 1];
        bool[] frozenTokens = new bool[gaps.Count];
        bool any = false;

        foreach (TextSpan region in suppressed)
        {
            foreach (SyntaxNode node in root.DescendantNodes(node => !region.Contains(node.Span)))
            {
                if (!node.Span.IsEmpty && region.Contains(node.Span))
                {
                    _ = frozen.Add(node);
                }
            }

            foreach (SyntaxToken token in root.DescendantTokens(node => node.FullSpan.OverlapsWith(region)))
            {
                if (!gaps.TryGetIndex(token, out int index))
                {
                    continue;
                }

                // The file end is zero-width but owns the trailing trivia of a region that runs to the end.
                if (
                    (
                        !token.Span.IsEmpty
                        || token.IsKind(SyntaxKind.EndOfFileToken)
                    )
                    && region.Contains(token.Span)
                )
                {
                    frozenTokens[index] = true;
                    frozenGaps[index] = true;
                    frozenGaps[gaps.GetTrailingGapIndex(index)] = true;
                    any = true;

                    continue;
                }

                if (
                    TextSpan.FromBounds(token.FullSpan.Start, token.SpanStart)
                        .OverlapsWith(region)
                )
                {
                    frozenGaps[index] = true;
                    any = true;
                }

                if (
                    TextSpan.FromBounds(token.Span.End, token.FullSpan.End)
                        .OverlapsWith(region)
                )
                {
                    frozenGaps[gaps.GetTrailingGapIndex(index)] = true;
                    any = true;
                }
            }
        }

        foreach (SyntaxNode node in frozen)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (
                !gaps.TryGetIndex(
                    node.GetFirstToken(includeZeroWidth: true),
                    out int first
                )
                || !gaps.TryGetIndex(
                    node.GetLastToken(includeZeroWidth: true),
                    out int last
                )
            )
            {
                continue;
            }

            for (int index = first; index <= last; index++)
            {
                frozenTokens[index] = true;
                frozenGaps[index] = true;
            }

            frozenGaps[gaps.GetTrailingGapIndex(last)] = true;
            any = true;
        }

        if (any)
        {
            gaps.MarkFrozen(frozenGaps, frozenTokens, frozen);
        }
    }
}
