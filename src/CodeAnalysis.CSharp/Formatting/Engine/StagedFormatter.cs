using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

/// <summary>
/// Runs the four formatting stages over the original connected tree:
/// 1. inline spacing, 2. unconditional joins, 3. layout and structural indentation (top-down, children left to
/// right, with post-child reconciliation), 4. text changes for a fix or diagnostic owners for analysis.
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
        SemanticModel semanticModel,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (root.ContainsParserErrors())
        {
            return [];
        }

        GapTable gaps = CreateGapTable(root, semanticModel, cancellationToken);
        FormatContext context = CreateContext(gaps, options, semanticModel, cancellationToken);

        List<(SyntaxNode Node, ISyntaxFormatter Formatter)> formatted =
            CollectFormattedNodes(root, gaps, cancellationToken);

        foreach ((SyntaxNode node, ISyntaxFormatter formatter) in formatted)
        {
            cancellationToken.ThrowIfCancellationRequested();
            formatter.NormalizeInlineSpacing(node, context);
        }

        foreach ((SyntaxNode node, ISyntaxFormatter formatter) in formatted)
        {
            cancellationToken.ThrowIfCancellationRequested();
            formatter.Join(node, context);
        }

        RunLayout(root, gaps, context, cancellationToken);

        return gaps.GetChanges();
    }

    /// <summary>
    /// Returns the outermost nodes whose own formatting changes the text, with their reported spans, pruned to
    /// <paramref name="filterSpan"/> when supplied. Stages 1 and 2 prepare the whole tree first, as when formatting.
    /// Each node's layout is then checked against the prepared tree; the node is reported when a gap it wrote in any
    /// stage differs from the source, its layout is rolled back, and its subtree is not checked. An unchanged layout is
    /// kept, so descendants see their real position (a break the node's Join removed and its layout restored).
    /// Trees with parser errors return none.
    /// </summary>
    /// <example>In <c>class C { void M( ) { } }</c>, the class reports when it moves its members; its members are
    /// then not checked.</example>
    internal static List<(SyntaxNode Owner, TextSpan ReportedSpan)> Analyze(
        SyntaxNode root,
        FormattingOptions options,
        SemanticModel semanticModel,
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

        (
            List<(SyntaxNode Owner, TextSpan ReportedSpan)> reported,
            bool hadEdits
        )
            = AnalyzeCore(
                root,
                options,
                semanticModel,
                errorNodes: null,
                filterSpan,
                cancellationToken
            );

        // When no stage wrote any edit and no owner was reported, freezing error nodes cannot produce a diagnostic.
        if (reported.Count == 0 && !hadEdits)
        {
            return reported;
        }

        HashSet<SyntaxNode> errorNodes = FrozenRegions.CollectErrorNodes(root, semanticModel, cancellationToken);

        return errorNodes.Count == 0
            ? reported
            : AnalyzeCore(
                root,
                options,
                semanticModel,
                errorNodes,
                filterSpan,
                cancellationToken
            )
                .Reported;
    }

    private static (List<(SyntaxNode Owner, TextSpan ReportedSpan)> Reported, bool HadEdits) AnalyzeCore(
        SyntaxNode root,
        FormattingOptions options,
        SemanticModel semanticModel,
        HashSet<SyntaxNode>? errorNodes,
        TextSpan? filterSpan,
        CancellationToken cancellationToken
    )
    {
        GapTable gaps = new(root, cancellationToken);

        if (errorNodes is null)
        {
            FrozenRegions.Mark(
                gaps,
                root,
                semanticModel,
                cancellationToken,
                includeErrorDiagnostics: false
            );
        }
        else
        {
            FrozenRegions.Mark(gaps, root, errorNodes, cancellationToken);
        }

        FormatContext context = CreateContext(gaps, options, semanticModel, cancellationToken);
        List<(SyntaxNode, TextSpan)> reported = [];

        // Stages 1 and 2 prepare the whole tree as formatting does; each node keeps only the gaps it actually wrote.
        List<(SyntaxNode Node, ISyntaxFormatter Formatter)> formatted =
            CollectFormattedNodes(root, gaps, cancellationToken);

        Dictionary<SyntaxNode, List<(int Index, bool IsToken)>>? preparedWrites = null;

        foreach ((SyntaxNode node, ISyntaxFormatter formatter) in formatted)
        {
            cancellationToken.ThrowIfCancellationRequested();

            int checkpoint = gaps.Checkpoint();

            formatter.NormalizeInlineSpacing(node, context);

            if (gaps.UndoCount > checkpoint)
            {
                RecordPreparedWrites(node, gaps, checkpoint, ref preparedWrites);
            }
        }

        foreach ((SyntaxNode node, ISyntaxFormatter formatter) in formatted)
        {
            cancellationToken.ThrowIfCancellationRequested();

            int checkpoint = gaps.Checkpoint();

            formatter.Join(node, context);

            if (gaps.UndoCount > checkpoint)
            {
                RecordPreparedWrites(node, gaps, checkpoint, ref preparedWrites);
            }
        }

        gaps.ClearUndo();

        Stack<SyntaxNode> stack = new();
        stack.Push(root);

        while (stack.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            SyntaxNode node = stack.Pop();

            if (IsSkipped(node, gaps)
                || (
                    filterSpan is { } span
                    && !node.FullSpan.IntersectsWith(span)
                )
            )
            {
                continue;
            }

            if (FormatterRegistry.Get(node.Kind()) is { } formatter)
            {
                int checkpoint = gaps.Checkpoint();

                formatter.ReformatLayout(node, context);

                // A node changes the text when a gap it wrote, in preparation or layout, differs from the source.
                bool changed =
                    (
                        preparedWrites is not null
                        && preparedWrites.TryGetValue(node, out List<(int Index, bool IsToken)>? prepared)
                        && gaps.DiffersFromSource(prepared)
                    )
                    || gaps.DiffersFromSourceSince(checkpoint);

                if (changed)
                {
                    gaps.Rollback(checkpoint);

                    if (filterSpan is not { } filter
                        || node.Span.IntersectsWith(filter)
                    )
                    {
                        reported.Add((node, GetReportedSpan(node, gaps)));
                    }

                    continue;
                }

                gaps.ClearUndo();
            }

            PushChildren(stack, node);
        }

        return (reported, gaps.HasEdits);
    }

    /// <summary>Records the gaps and tokens written since <paramref name="checkpoint"/> under <paramref name="node"/>.</summary>
    private static void RecordPreparedWrites(
        SyntaxNode node,
        GapTable gaps,
        int checkpoint,
        ref Dictionary<SyntaxNode, List<(int Index, bool IsToken)>>? preparedWrites
    )
    {
        preparedWrites ??= [];

        if (!preparedWrites.TryGetValue(node, out List<(int Index, bool IsToken)>? written))
        {
            written = [];
            preparedWrites[node] = written;
        }

        gaps.CollectWritesSince(checkpoint, written);
    }

    /// <summary>
    /// Returns the reported span of an owner: from its first token outside a frozen region to its end.
    /// </summary>
    private static TextSpan GetReportedSpan(SyntaxNode owner, GapTable gaps)
    {
        SyntaxToken first = owner.GetFirstToken();

        while (
            first.RawKind != 0
            && first.Span.End <= owner.Span.End
            && gaps.TryGetIndex(first, out int index)
            && gaps.IsFrozenToken(index)
        )
        {
            first = first.GetNextToken(includeZeroWidth: true);
        }

        return first.RawKind != 0
            && first.SpanStart <= owner.Span.End
                ? TextSpan.FromBounds(first.SpanStart, owner.Span.End)
                : owner.Span;
    }

    /// <summary>Builds the gap table with its frozen regions marked.</summary>
    private static GapTable CreateGapTable(
        SyntaxNode root,
        SemanticModel semanticModel,
        CancellationToken cancellationToken
    )
    {
        GapTable gaps = new(root, cancellationToken);

        FrozenRegions.Mark(gaps, root, semanticModel, cancellationToken);

        return gaps;
    }

    private static FormatContext CreateContext(
        GapTable gaps,
        FormattingOptions options,
        SemanticModel semanticModel,
        CancellationToken cancellationToken
    ) =>
        new(
            gaps,
            options,
            options.CreateEndOfLineTrivia(gaps.Root, cancellationToken),
            semanticModel,
            cancellationToken
        );

    /// <summary>
    /// Stage 3: visits nodes top-down, children left to right; each formatter reconciles after its children.
    /// </summary>
    private static void RunLayout(
        SyntaxNode root,
        GapTable gaps,
        FormatContext context,
        CancellationToken cancellationToken
    )
    {
        Stack<
            (
                SyntaxNode Node,
                ISyntaxFormatter? Formatter,
                bool Exit,
                int VersionBefore
            )
        > stack = new();

        stack.Push((root, null, false, 0));

        while (stack.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            (
                SyntaxNode node,
                ISyntaxFormatter? formatter,
                bool exit,
                int versionBefore
            )
                = stack.Pop();

            if (exit)
            {
                if (gaps.Version != versionBefore)
                {
                    formatter!.FormatAfterChildren(node, context);
                }

                continue;
            }

            if (IsSkipped(node, gaps))
            {
                continue;
            }

            formatter = FormatterRegistry.Get(node.Kind());

            if (formatter is not null)
            {
                int entryVersion = gaps.Version;
                formatter.ReformatLayout(node, context);

                stack.Push((node, formatter, true, entryVersion));
            }

            (SyntaxNode Left, SyntaxNode Right)? swapped = formatter?.GetWidthPriorityPair(node, context);
            ChildSyntaxList children = node.ChildNodesAndTokens();

            for (int index = children.Count - 1; index >= 0; index--)
            {
                if (children[index].AsNode() is { } child)
                {
                    // Children push in reverse onto a LIFO stack so they pop left-to-right;
                    // swapping (left, right) here makes right format first so it reduces width before left measures.
                    if (swapped is var (left, right))
                    {
                        if (child == left)
                        {
                            child = right;
                        }
                        else if (child == right)
                        {
                            child = left;
                        }
                    }

                    stack.Push((child, null, false, 0));
                }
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

            if (FormatterRegistry.Get(node.Kind()) is { } formatter)
            {
                nodes.Add((node, formatter));
            }

            PushChildren(stack, node);
        }

        return nodes;
    }

    /// <summary>Pushes child nodes right to left, so they pop left to right.</summary>
    private static void PushChildren(Stack<SyntaxNode> stack, SyntaxNode node)
    {
        ChildSyntaxList children = node.ChildNodesAndTokens();

        for (int index = children.Count - 1; index >= 0; index--)
        {
            if (children[index].AsNode() is { } child)
            {
                stack.Push(child);
            }
        }
    }

    private static bool IsSkipped(SyntaxNode node, GapTable gaps) =>
        gaps.IsFrozenNode(node)
        || node.ContainsParserErrors();
}
