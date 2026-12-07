using System.Collections.Generic;
using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Places the for statement's parentheses, header sections, initializer/incrementor entries and body.</summary>
/// <example>With statement level 2 and default options:
/// <code>
/// // Before:
///         for (i = 0, j = n; i &lt; j;
///             i++) continue;
/// // After:
///         for (
///             i = 0,
///                 j = n;
///             i &lt; j;
///             i++
///         )
///             continue;
/// // Before (the authored break before ')' keeps the header expanded):
///         for (int i = 0; i &lt; n; i++
///         ) continue;
/// // After:
///         for (
///             int i = 0;
///             i &lt; n;
///             i++
///         )
///             continue;
/// </code>
/// </example>
internal sealed class ForStatementFormatter
    : SyntaxFormatter<ForStatementSyntax>
{
    internal static ForStatementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ForStatementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    // Only a header with no parts keeps a space before the closer: for (; ; ).
                    _
                        when
                            left.Is(node.SecondSemicolonToken)
                            && right.Is(node.CloseParenToken)
                        => node.Declaration is null
                            && node.Initializers.Count == 0
                            && node.Condition is null
                            ? InlineSeparator.Space
                            : InlineSeparator.None,

                    _ when left.Is(node.ForKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                    _ when left.Is(node.Declaration) => InlineSeparator.None,
                    _ when left.Is(node.FirstSemicolonToken) => InlineSeparator.Space,
                    _ when left.Is(node.Condition) => InlineSeparator.None,
                    _ when left.IsIn(node.Incrementors) => InlineSeparator.None,
                    _ when left.Is(node.CloseParenToken) => InlineSeparator.Space,
                    _ when left.IsIn(node.Initializers) => InlineSeparator.None,
                    _ when left.IsSeparatorOf(node.Initializers) => InlineSeparator.Space,
                    _ when left.IsSeparatorOf(node.Incrementors) => InlineSeparator.Space,
                    _ when right.IsIn(node.Incrementors) => InlineSeparator.Space,
                    _ => null
                }
        );

    private const uint CompactHeaderLengthThreshold = 50;

    protected override void Join(ForStatementSyntax node, FormatContext context)
    {
        _ = context.JoinWhitespaceOnly(node.ForKeyword, node.OpenParenToken, InlineSeparator.Space);

        List<SyntaxNodeOrToken> parts = GetHeaderParts(node);

        for (int index = 1; index < parts.Count; index++)
        {
            SyntaxNodeOrToken previous = parts[index - 1];
            SyntaxNodeOrToken part = parts[index];

            bool joins =
                part.IsKind(SyntaxKind.CommaToken)
                || (
                    part.IsKind(SyntaxKind.SemicolonToken)
                    && previous.Kind()
                        is not (
                            SyntaxKind.OpenParenToken
                            or SyntaxKind.SemicolonToken
                        )
                );

            if (joins)
            {
                _ = context.JoinWhitespaceOnly(previous, part, InlineSeparator.None);
            }
        }
    }

    protected override void ReformatLayout(ForStatementSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        bool leading = context.IsLeading(node);

        bool openerInline = context.OnSameLine(node.ForKeyword, node.OpenParenToken);
        uint parenIndent = indent + (openerInline ? 0u : 1u);

        uint bodyIndent =
            node.Statement is BlockSyntax
                ? indent
                : indent + 1;

        _ = context.ReformatBoundary(
            node.ForKeyword,
            node.OpenParenToken,
            BoundaryLayout.Structural(parenIndent, breakRequired: false)
        );

        _ = context.ReformatBoundary(
            node.CloseParenToken,
            node.Statement,
            BoundaryLayout.Structural(bodyIndent, breakRequired: true)
        );

        SyntaxToken first = context.NextToken(node.OpenParenToken);
        SyntaxToken last = context.PreviousToken(node.CloseParenToken);

        bool expanded =
            context.HasBreakBetweenDirectParts(node, node.OpenParenToken, last)
            || !context.OnSameLine(last, node.CloseParenToken)
            || (
                node.Declaration is { } declaration
                && context.WillBeMultiline(declaration)
            )
            || (
                node.Condition is { } condition
                && context.WillBeMultiline(condition)
            )
            || node.Initializers.Any(entry => context.WillBeMultiline(entry))
            || node.Incrementors.Any(entry => context.WillBeMultiline(entry))
            || node.Declaration is { Variables.Count: > 1 }
            || (
                (
                    node.Initializers.Count > 1
                    || node.Incrementors.Count > 1
                )
                && context.IsSyntaxWidthExceeded(first, last, CompactHeaderLengthThreshold)
            );

        ReformatHeader(node, context, parenIndent, expanded);

        if (!expanded
            && openerInline
            && !(leading && context.FollowsNarrowLeftPart(first))
            && context.IsMaxLineLengthExceeded(node.GetFirstToken())
        )
        {
            ReformatHeader(node, context, parenIndent, expanded: true);
        }
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ForStatementSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.ApplyGuardedParentheses(
            parent,
            child,
            parent.ForKeyword,
            parent.OpenParenToken,
            parent.CloseParenToken,
            child.Kind() switch
            {
                SyntaxKind.OpenParenToken
                or SyntaxKind.CloseParenToken
                    => (parent, 0u),

                SyntaxKind.VariableDeclaration => (parent, context.IsLineLeading(child) ? 1u : 0u),

                _
                    when
                        child.AsNode() is ExpressionSyntax expression
                        && context.IsLineLeading(child)
                        && (
                            parent.Initializers.IndexOf(expression) > 0
                            || parent.Incrementors.IndexOf(expression) > 0
                        )
                    => (parent, 2u),

                _ => context.GetDefaultChildBaseline(parent, child)
            }
        );

    private static void ReformatHeader(ForStatementSyntax node, FormatContext context, uint indent, bool expanded)
    {
        List<SyntaxNodeOrToken> parts = GetHeaderParts(node);

        for (int index = 1; index < parts.Count; index++)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            SyntaxNodeOrToken previous = parts[index - 1];
            SyntaxNodeOrToken part = parts[index];

            bool atSectionStart =
                previous.Kind()
                    is SyntaxKind.OpenParenToken
                    or SyntaxKind.SemicolonToken;

            if (part.IsKind(SyntaxKind.CloseParenToken))
            {
                Place(previous, part, indent, expanded);
            }
            else if (part.IsKind(SyntaxKind.CommaToken))
            {
                Place(previous, part, indent + 2, required: false);
            }
            else if (
                part.IsKind(SyntaxKind.SemicolonToken)
                && !atSectionStart
            )
            {
                Place(previous, part, indent + 1, required: false);
            }
            else
            {
                uint partIndent =
                    indent
                    + (previous.IsKind(SyntaxKind.CommaToken) ? 2u : 1u);

                Place(previous, part, partIndent, expanded);
            }
        }

        void Place(SyntaxNodeOrToken previous, SyntaxNodeOrToken part, uint partIndent, bool required) =>
            _ = context.ReformatBoundary(previous, part, BoundaryLayout.Structural(partIndent, required));
    }

    private static List<SyntaxNodeOrToken> GetHeaderParts(ForStatementSyntax node)
    {
        List<SyntaxNodeOrToken> parts = [node.OpenParenToken];

        if (node.Declaration is { } declaration)
        {
            parts.Add(declaration);
        }
        else
        {
            parts.AddRange(node.Initializers.GetWithSeparators());
        }

        parts.Add(node.FirstSemicolonToken);

        if (node.Condition is { } condition)
        {
            parts.Add(condition);
        }

        parts.Add(node.SecondSemicolonToken);
        parts.AddRange(node.Incrementors.GetWithSeparators());
        parts.Add(node.CloseParenToken);

        return parts;
    }
}
