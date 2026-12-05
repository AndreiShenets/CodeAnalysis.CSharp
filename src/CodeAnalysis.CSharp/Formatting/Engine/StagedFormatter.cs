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
        GapTable gaps = CreateGapTable(root, semanticModel, cancellationToken);
        FormatContext context = CreateContext(gaps, options, semanticModel, cancellationToken);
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

        RunLayout(root, gaps, context, cancellationToken);

        return gaps.GetChanges();
    }

    /// <summary>
    /// Returns the outermost nodes whose own formatting changes the text, with their reported spans, pruned to
    /// <paramref name="filterSpan"/> when supplied. Each node is checked against the original text: its writes
    /// are rolled back, and the subtree of a changing node is not checked. Trees with parser errors return none.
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

        GapTable gaps = CreateGapTable(root, semanticModel, cancellationToken);
        FormatContext context = CreateContext(gaps, options, semanticModel, cancellationToken);
        List<(SyntaxNode, TextSpan)> reported = [];

        // Width predictions read the separators Stage 1 selects for every gap, so record them all first.
        int start = gaps.Checkpoint();

        foreach ((SyntaxNode node, ISyntaxFormatter formatter) in CollectFormattedNodes(root, gaps, cancellationToken))
        {
            context.CurrentOwner = node;
            formatter.NormalizeInlineSpacing(node, context);
        }

        gaps.Rollback(start);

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

                context.CurrentOwner = node;

                formatter.NormalizeInlineSpacing(node, context);
                formatter.Join(node, context);
                formatter.ReformatLayout(node, context);

                bool changed = gaps.HasChangesSince(checkpoint);

                gaps.Rollback(checkpoint);

                if (changed)
                {
                    if (filterSpan is not { } filter || node.Span.IntersectsWith(filter))
                    {
                        reported.Add((node, GetReportedSpan(node, gaps)));
                    }

                    continue;
                }
            }

            PushChildren(stack, node);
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
        Stack<(SyntaxNode Node, bool Exit)> stack = new();
        stack.Push((root, false));

        while (stack.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            (SyntaxNode node, bool exit) = stack.Pop();
            ISyntaxFormatter? formatter = FormatterRegistry.Get(node.Kind());

            context.CurrentOwner = node;

            if (exit)
            {
                formatter?.FormatAfterChildren(node, context);

                continue;
            }

            if (IsSkipped(node, gaps))
            {
                continue;
            }

            formatter?.ReformatLayout(node, context);

            stack.Push((node, true));

            ChildSyntaxList children = node.ChildNodesAndTokens();

            for (int index = children.Count - 1; index >= 0; index--)
            {
                if (children[index].AsNode() is { } child)
                {
                    stack.Push((child, false));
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
        gaps.IsFrozenNode(node) || node.ContainsParserErrors();
}
