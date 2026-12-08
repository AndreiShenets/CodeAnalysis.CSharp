using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

/// <summary>
/// Multiline prediction: each owner answers for its own node through <see cref="ISyntaxFormatter.WillBeMultiline"/>;
/// unsupported kinds keep their breaks and answer from their direct parts. Results are memoized per layout
/// <see cref="GapTable.Version"/>, so a prediction never outlives the layout it measured.
/// </summary>
internal sealed partial class FormatContext
{
    private readonly Dictionary<(SyntaxNode Node, bool IncludeWidth), (bool Result, int Version)> _multiline = [];

    /// <summary>
    /// Predicts whether a node will span lines once its owner formats it. With <paramref name="includeWidth"/>, the
    /// owner's width steps count too.
    /// </summary>
    internal bool WillBeMultiline(SyntaxNode node, bool includeWidth = true)
    {
        CancellationToken.ThrowIfCancellationRequested();

        int version = _gaps.Version;

        if (
            _multiline.TryGetValue(
                (node, includeWidth),
                out (bool Result, int Version) memo
            )
            && memo.Version == version
        )
        {
            return memo.Result;
        }

        bool result =
            FormatterRegistry.Get(node.Kind()) is { } formatter
                ? formatter.WillBeMultiline(node, this, includeWidth)
                : WillUnsupportedBeMultiline(node, includeWidth);

        _multiline[(node, includeWidth)] = (result, version);

        return result;
    }

    /// <summary>
    /// The default prediction: a break between direct parts, a direct child that will be multiline, or a direct
    /// multiline token such as a verbatim string.
    /// </summary>
    internal bool IsMultilineByDefault(SyntaxNode node, bool includeWidth) =>
        IsMultilineByDirectParts(node, includeWidth)
        || HasMultilineChildToken(node);

    /// <summary>Tests whether a node has a direct token whose text spans lines.</summary>
    private bool HasMultilineChildToken(SyntaxNode node)
    {
        foreach (SyntaxNodeOrToken child in node.ChildNodesAndTokens())
        {
            if (child.IsToken && TokenSpansLines(child.AsToken()))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Tests whether a node is multiline through its direct parts: a break between adjacent parts, or a direct
    /// child node that will be multiline.
    /// </summary>
    internal bool IsMultilineByDirectParts(SyntaxNode node, bool includeWidth)
    {
        SyntaxToken previous = default;

        foreach (SyntaxNodeOrToken part in node.ChildNodesAndTokens())
        {
            if (part.FullSpan.IsEmpty)
            {
                continue;
            }

            SyntaxToken first = FirstToken(part);

            if (previous.RawKind != 0
                && !OnSameLine(previous, first)
            )
            {
                return true;
            }

            if (part.IsNode
                && WillBeMultiline(part.AsNode()!, includeWidth)
            )
            {
                return true;
            }

            previous = LastToken(part);
        }

        return false;
    }

    /// <summary>
    /// Tests whether a node spans lines now and will stay multiline. Owners decide blank lines between siblings from
    /// it: a sibling that becomes multiline only through its own width reductions gets its blank lines when the owner
    /// reconciles after its children, so the diagnostic stays on that sibling.
    /// </summary>
    internal bool StaysMultiline(SyntaxNode node) =>
        SpansLines(node.GetFirstToken(), node.GetLastToken())
        && WillBeMultiline(node);

    /// <summary>
    /// Tests whether a delimited list is authored multiline: a break at an owned boundary after the Join stage, or an
    /// entry that will be multiline.
    /// </summary>
    internal bool IsAuthoredMultiline(
        SyntaxToken opener,
        SyntaxNodeOrTokenList entriesAndSeparators,
        SyntaxToken closer,
        bool includeWidth = true
    )
    {
        SyntaxToken previous = opener;

        foreach (SyntaxNodeOrToken child in entriesAndSeparators)
        {
            CancellationToken.ThrowIfCancellationRequested();

            if (!OnSameLine(previous, FirstToken(child)))
            {
                return true;
            }

            if (child.IsNode
                && WillBeMultiline(child.AsNode()!, includeWidth)
            )
            {
                return true;
            }

            previous = LastToken(child);
        }

        return !OnSameLine(previous, closer);
    }

    /// <summary>Tests whether any two adjacent direct parts of a node are on different lines.</summary>
    internal bool HasBreakBetweenDirectParts(SyntaxNode node)
    {
        SyntaxToken previous = default;

        foreach (SyntaxNodeOrToken part in node.ChildNodesAndTokens())
        {
            if (part.FullSpan.IsEmpty)
            {
                continue;
            }

            if (previous.RawKind != 0
                && !OnSameLine(previous, FirstToken(part))
            )
            {
                return true;
            }

            previous = LastToken(part);
        }

        return false;
    }

    /// <summary>Tests for a break between direct parts lying from <paramref name="first"/> through <paramref name="last"/>.</summary>
    internal bool HasBreakBetweenDirectParts(SyntaxNode node, SyntaxToken first, SyntaxToken last)
    {
        SyntaxToken previous = default;

        foreach (SyntaxNodeOrToken part in node.ChildNodesAndTokens())
        {
            if (part.FullSpan.IsEmpty
                || part.SpanStart < first.SpanStart
                || part.Span.End > last.Span.End
            )
            {
                continue;
            }

            if (previous.RawKind != 0
                && !OnSameLine(previous, FirstToken(part))
            )
            {
                return true;
            }

            previous = LastToken(part);
        }

        return false;
    }

    /// <summary>Tests whether a direct child lying from <paramref name="first"/> through <paramref name="last"/> will be multiline.</summary>
    internal bool HasPartThatWillBeMultiline(SyntaxNode node, SyntaxToken first, SyntaxToken last, bool includeWidth)
    {
        foreach (SyntaxNode part in node.ChildNodes())
        {
            if (part.SpanStart >= first.SpanStart
                && part.Span.End <= last.Span.End
                && WillBeMultiline(part, includeWidth)
            )
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Predicts a range of direct parts: a break between them, or one that will be multiline.</summary>
    internal bool WillBeMultilineByDirectParts(
        SyntaxNode node,
        SyntaxToken first,
        SyntaxToken last,
        bool includeWidth
    ) =>
        HasBreakBetweenDirectParts(node, first, last)
        || HasPartThatWillBeMultiline(node, first, last, includeWidth);

    /// <summary>
    /// Predicts a statement whose whitespace-only break before its terminator joins: multiline only through its
    /// other breaks, a protected terminator, or a part that will be multiline.
    /// </summary>
    internal bool WillBeMultilineWithJoinedTerminator(SyntaxNode node, SyntaxToken terminator, bool includeWidth)
    {
        SyntaxNodeOrToken preceding = default;

        foreach (SyntaxNodeOrToken part in node.ChildNodesAndTokens())
        {
            if (part == terminator)
            {
                break;
            }

            if (!part.FullSpan.IsEmpty)
            {
                preceding = part;
            }
        }

        return preceding.RawKind != 0
            && (
                HasBreakBetweenDirectParts(
                    node,
                    node.GetFirstToken(),
                    PreviousToken(terminator)
                )
                || StaysSeparated(preceding, terminator)
                || HasPartThatWillBeMultiline(
                    node,
                    node.GetFirstToken(),
                    terminator,
                    includeWidth
                )
            );
    }

    /// <summary>
    /// Unsupported kinds keep their breaks: their current span or a direct child's prediction. Invisible wrappers
    /// answer through their single wrapped child.
    /// </summary>
    private bool WillUnsupportedBeMultiline(SyntaxNode node, bool includeWidth) =>
        node switch
        {
            ElementBindingExpressionSyntax binding => WillBeMultiline(binding.ArgumentList, includeWidth),
            ExpressionElementSyntax element => WillBeMultiline(element.Expression, includeWidth),
            ConstantPatternSyntax pattern => WillBeMultiline(pattern.Expression, includeWidth),
            _ => IsMultilineByDefault(node, includeWidth)
        };
}
