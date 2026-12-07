using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

/// <summary>
/// The syntax-owner contract: one stateless singleton per concrete syntax class, dispatched by
/// <see cref="FormatterRegistry"/>. Each method observes the connected tree through <see cref="FormatContext"/>.
/// </summary>
internal interface ISyntaxFormatter
{
    /// <summary>Stage 1: sets the same-line whitespace-only gaps owned by the node.</summary>
    void NormalizeInlineSpacing(SyntaxNode node, FormatContext context);

    /// <summary>Stage 2: applies the node's unconditional, width-free whitespace-only joins.</summary>
    void Join(SyntaxNode node, FormatContext context);

    /// <summary>Stage 3, before children: expansion, chopping, width reduction and owned indentation.</summary>
    void ReformatLayout(SyntaxNode node, FormatContext context);

    /// <summary>Stage 3, after children: reconciles owned spacing that depends on how children formatted.</summary>
    void FormatAfterChildren(SyntaxNode node, FormatContext context);

    /// <summary>Predicts whether the node will span lines once formatted, with or without its width steps.</summary>
    bool WillBeMultiline(SyntaxNode node, FormatContext context, bool includeWidth);

    /// <summary>Returns a direct child's structural baseline source and offset.</summary>
    (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        SyntaxNode parent,
        SyntaxNodeOrToken child,
        FormatContext context
    );

    /// <summary>
    /// Returns a competing horizontal child pair whose Stage 3 visit order swaps (<c>Right</c> before <c>Left</c>),
    /// or <see langword="null"/> for the default left-to-right order.
    /// </summary>
    (SyntaxNode Left, SyntaxNode Right)? GetWidthPriorityPair(SyntaxNode node, FormatContext context);
}

/// <summary>
/// Typed base for syntax formatters. Every method has a neutral default: no spacing, joins or layout; reconciliation re-runs layout; multiline
/// from direct parts; and the line-leading child baseline rule.
/// </summary>
internal abstract class SyntaxFormatter<TNode>
    : ISyntaxFormatter
    where TNode : SyntaxNode
{
    void ISyntaxFormatter.NormalizeInlineSpacing(SyntaxNode node, FormatContext context) =>
        NormalizeInlineSpacing((TNode)node, context);

    void ISyntaxFormatter.Join(SyntaxNode node, FormatContext context) => Join((TNode)node, context);

    void ISyntaxFormatter.ReformatLayout(SyntaxNode node, FormatContext context) =>
        ReformatLayout((TNode)node, context);

    void ISyntaxFormatter.FormatAfterChildren(SyntaxNode node, FormatContext context) =>
        FormatAfterChildren((TNode)node, context);

    bool ISyntaxFormatter.WillBeMultiline(SyntaxNode node, FormatContext context, bool includeWidth) =>
        WillBeMultiline((TNode)node, context, includeWidth);

    (SyntaxNodeOrToken Source, uint Offset) ISyntaxFormatter.GetChildBaseline(
        SyntaxNode parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        GetChildBaseline((TNode)parent, child, context);

    (SyntaxNode Left, SyntaxNode Right)? ISyntaxFormatter.GetWidthPriorityPair(
        SyntaxNode node,
        FormatContext context
    ) =>
        GetWidthPriorityPair((TNode)node, context);

    protected virtual void NormalizeInlineSpacing(TNode node, FormatContext context)
    {
    }

    protected virtual void Join(TNode node, FormatContext context)
    {
    }

    protected virtual void ReformatLayout(TNode node, FormatContext context)
    {
    }

    /// <summary>Reconciles after children by re-running the owner's layout against their final shape.</summary>
    protected virtual void FormatAfterChildren(TNode node, FormatContext context) => ReformatLayout(node, context);

    protected virtual bool WillBeMultiline(TNode node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDefault(node, includeWidth);

    protected virtual (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        TNode parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetDefaultChildBaseline(parent, child);

    protected virtual (SyntaxNode Left, SyntaxNode Right)? GetWidthPriorityPair(TNode node, FormatContext context) =>
        null;
}
