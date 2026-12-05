using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

/// <summary>
/// Runs the four formatting stages over the original connected tree:
/// 1. inline spacing, 2. unconditional joins, 3. layout and structural indentation (top-down, children right to
/// left, with post-child reconciliation), 4. text changes for a fix or diagnostic owners for analysis.
/// </summary>
/// <remarks>
/// Traversal is iterative, so arbitrarily deep syntax cannot overflow the stack. Frozen nodes (compile errors and
/// suppressed regions) and nodes with parser errors are skipped with their subtrees.
/// </remarks>
internal static class StagedFormatter
{
    /// <summary>Formats a tree and returns its sorted, non-overlapping text changes.</summary>
    /// <example>For <c>class C { void M() { return; } }</c> with default options, the changes expand both bodies.
    /// </example>
    internal static List<TextChange> Format(
        SyntaxNode root,
        FormattingOptions options,
        SemanticModel? semanticModel,
        CancellationToken cancellationToken
    )
    {
        FormatContext context = Run(root, options, semanticModel, analysisOnly: false, cancellationToken);

        return context.Gaps.GetChanges();
    }

    /// <summary>
    /// Returns the outermost syntax owners whose formatters changed the final text, pruned to
    /// <paramref name="filterSpan"/> when supplied. Trees with parser errors return no owners.
    /// </summary>
    internal static List<(SyntaxNode Owner, TextSpan ReportedSpan)> Analyze(
        SyntaxNode root,
        FormattingOptions options,
        SemanticModel? semanticModel,
        CancellationToken cancellationToken,
        TextSpan? filterSpan = null
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (root.ContainsParserErrors()
            || (
                filterSpan is not null
                && !root.FullSpan.IntersectsWith(filterSpan.Value)
            )
        )
        {
            return [];
        }

        FormatContext context = Run(root, options, semanticModel, analysisOnly: true, cancellationToken);
        GapTable gaps = context.Gaps;
        HashSet<SyntaxNode> changed = [];

        foreach (int gapIndex in gaps.GetChangedGaps())
        {
            if (context.GapOwners.TryGetValue(gapIndex, out SyntaxNode? owner)
                || (owner = GetGapOwner(gaps, gapIndex)) is not null
            )
            {
                _ = changed.Add(owner);
            }
        }

        foreach (int tokenIndex in gaps.GetChangedTokens())
        {
            if (context.TokenOwners.TryGetValue(tokenIndex, out SyntaxNode? owner))
            {
                _ = changed.Add(owner);
            }
        }

        List<SyntaxNode> owners = [];

        foreach (SyntaxNode owner in changed)
        {
            if (filterSpan is { } span && !owner.Span.IntersectsWith(span))
            {
                continue;
            }

            bool outermost = true;

            for (SyntaxNode? ancestor = owner.Parent; ancestor is not null; ancestor = ancestor.Parent)
            {
                if (changed.Contains(ancestor))
                {
                    outermost = false;
                    break;
                }
            }

            if (outermost)
            {
                owners.Add(owner);
            }
        }

        owners.Sort(static (left, right) => left.SpanStart.CompareTo(right.SpanStart));

        List<(SyntaxNode, TextSpan)> reported = new(owners.Count);

        foreach (SyntaxNode owner in owners)
        {
            reported.Add((owner, GetReportedSpan(owner, gaps)));
        }

        return reported;
    }

    /// <summary>
    /// Returns the reported span of an owner: from its first token outside a frozen region to its end.
    /// </summary>
    private static TextSpan GetReportedSpan(SyntaxNode owner, GapTable gaps)
    {
        SyntaxToken first = owner.GetFirstToken();

        while (first.RawKind != 0
            && first.Span.End <= owner.Span.End
            && gaps.TryGetIndex(first, out int index)
            && gaps.IsFrozenToken(index)
        )
        {
            first = first.GetNextToken(includeZeroWidth: true);
        }

        return first.RawKind != 0 && first.SpanStart <= owner.Span.End
            ? TextSpan.FromBounds(first.SpanStart, owner.Span.End)
            : owner.Span;
    }

    internal static FormatContext Run(
        SyntaxNode root,
        FormattingOptions options,
        SemanticModel? semanticModel,
        bool analysisOnly,
        CancellationToken cancellationToken
    )
    {
        GapTable gaps = new(root, cancellationToken);

        FrozenRegions.Mark(gaps, root, semanticModel, cancellationToken);

        FormatContext context =
            new(
                gaps,
                options,
                options.CreateEndOfLineTrivia(root, cancellationToken),
                semanticModel,
                analysisOnly,
                cancellationToken
            );

        List<(SyntaxNode Node, ISyntaxFormatter Formatter)> formatted = CollectFormattedNodes(root, gaps, cancellationToken);

        foreach ((SyntaxNode node, ISyntaxFormatter formatter) in formatted)
        {
            cancellationToken.ThrowIfCancellationRequested();
            context.CurrentOwner = node;
            formatter.NormalizeInlineSpacing(node, context);
        }

        foreach ((SyntaxNode node, ISyntaxFormatter formatter) in formatted)
        {
            cancellationToken.ThrowIfCancellationRequested();
            context.CurrentOwner = node;
            formatter.Join(node, context);
        }

        RunLayout(root, context, cancellationToken);

        context.CurrentOwner = null;

        return context;
    }

    /// <summary>
    /// Stage 3: visits nodes top-down, children right to left, so the rightmost competing construct reduces
    /// first; each formatter reconciles after its children unless analyzing.
    /// </summary>
    private static void RunLayout(SyntaxNode root, FormatContext context, CancellationToken cancellationToken)
    {
        Stack<(SyntaxNode Node, bool Exit)> stack = new();
        stack.Push((root, false));

        while (stack.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            (SyntaxNode node, bool exit) = stack.Pop();
            ISyntaxFormatter? formatter = FormatterRegistry.Get(node);

            if (exit)
            {
                if (formatter is not null && !context.AnalysisOnly)
                {
                    context.CurrentOwner = node;
                    formatter.FormatAfterChildren(node, context);
                }

                continue;
            }

            if (IsSkipped(node, context.Gaps))
            {
                continue;
            }

            if (formatter is not null)
            {
                context.CurrentOwner = node;
                formatter.ReformatLayout(node, context);
            }

            stack.Push((node, true));

            // Pushed left to right, children pop right to left.
            foreach (SyntaxNode child in node.ChildNodes())
            {
                stack.Push((child, false));
            }
        }
    }

    private static List<(SyntaxNode Node, ISyntaxFormatter Formatter)> CollectFormattedNodes(
        SyntaxNode root,
        GapTable gaps,
        CancellationToken cancellationToken
    )
    {
        List<(SyntaxNode, ISyntaxFormatter)> nodes = [];
        Stack<SyntaxNode> stack = new();
        stack.Push(root);

        while (stack.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            SyntaxNode node = stack.Pop();

            if (IsSkipped(node, gaps))
            {
                continue;
            }

            if (FormatterRegistry.Get(node) is { } formatter)
            {
                nodes.Add((node, formatter));
            }

            ChildSyntaxList children = node.ChildNodesAndTokens();

            for (int index = children.Count - 1; index >= 0; index--)
            {
                if (children[index].AsNode() is { } child)
                {
                    stack.Push(child);
                }
            }
        }

        return nodes;
    }

    private static bool IsSkipped(SyntaxNode node, GapTable gaps) =>
        gaps.IsFrozenNode(node) || node.ContainsParserErrors();

    /// <summary>
    /// Returns the nearest supported ancestor of the lowest common ancestor of a gap's bordering tokens.
    /// </summary>
    private static SyntaxNode? GetGapOwner(GapTable gaps, int gapIndex)
    {
        SyntaxToken right = gaps[gapIndex];

        if (gapIndex == 0)
        {
            return right.Parent?.AncestorsAndSelf().FirstOrDefault(static node => FormatterRegistry.Get(node) is not null);
        }

        SyntaxToken left = gaps[gapIndex - 1];

        for (SyntaxNode? node = left.Parent; node is not null; node = node.Parent)
        {
            if (node.FullSpan.Contains(right.Span) || node.Span.End >= right.Span.End)
            {
                for (SyntaxNode? owner = node; owner is not null; owner = owner.Parent)
                {
                    if (FormatterRegistry.Get(owner) is not null)
                    {
                        return owner;
                    }
                }

                return null;
            }
        }

        return null;
    }
}
