using System;
using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Aligns a multiline interpolated raw string with its opener, as for plain raw strings: the closing
/// <c>"""</c> moves to the opener's level when the opener leads its line, otherwise to one level past the
/// code leading that line. Text lines move with it, keeping the value; with a column-zero closer, a first
/// line starting with an interpolation gets new indentation text before it. Lines starting inside an
/// interpolation, and interpolation interiors, belong to Interpolation. Other strings stay unchanged.
/// </summary>
/// <example>At string level 2 with default options:
/// <code>
/// // Before:
///         $"""
///             Name: {name}
///               Count: {count}
///             """
/// // After:
///         $"""
///         Name: {name}
///           Count: {count}
///         """
/// </code>
/// Before and after (unchanged): <c>$"Name: {name}"</c>, <c>$"""Name: {name}"""</c>.
/// </example>
internal sealed class InterpolatedStringExpressionFormatter
    : SyntaxFormatter<InterpolatedStringExpressionSyntax>
{
    internal static InterpolatedStringExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(InterpolatedStringExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        InterpolatedStringExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.StringStartToken) => InlineSeparator.None,
            _ when left.IsIn(node.Contents) => InlineSeparator.None,
            _ => null
        };

    protected override void ReformatLayout(InterpolatedStringExpressionSyntax node, FormatContext context)
    {
        SyntaxToken start = node.StringStartToken;

        if (!start.IsKind(SyntaxKind.InterpolatedMultiLineRawStringStartToken))
        {
            return;
        }

        SyntaxToken end = node.StringEndToken;
        string startText = context.GetText(start);
        string endText = context.GetText(end);
        ReadOnlySpan<char> oldIndentation = endText.GetLastLineIndentation();
        string newIndentation = context.GetRawStringCloserIndentation(node);

        if (oldIndentation.SequenceEqual(newIndentation.AsSpan())
            || context.IsFrozenToken(end)
        )
        {
            return;
        }

        SyntaxList<InterpolatedStringContentSyntax> contents = node.Contents;
        List<(SyntaxToken Token, string Text)> replacements = [];

        bool indentsFirstInterpolation =
            contents.Count > 0
            && contents[0] is InterpolationSyntax;

        if (indentsFirstInterpolation)
        {
            if (context.IsFrozenToken(start))
            {
                return;
            }

            // The connected tree has no text token before this hole. Append the indentation after the opener's break.
            string opener = start.Text;

            replacements.Add((start, opener + newIndentation));
        }

        for (int index = 0; index < contents.Count; index++)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            if (contents[index] is not InterpolatedStringTextSyntax textNode)
            {
                continue;
            }

            SyntaxToken token = textNode.TextToken;
            string originalText = context.GetText(token);

            string? aligned =
                originalText.ReplaceRawStringIndentation(
                    precedingLineBreak:
                        index == 0
                            ? startText[startText.Length - 1]
                            : null,
                    followingCharacter: index + 1 < contents.Count ? '{' : endText[0],
                    oldIndentation,
                    newIndentation,
                    context.CancellationToken
                );

            if (aligned is null
                || (
                    aligned != originalText
                    && context.IsFrozenToken(token)
                )
            )
            {
                return;
            }

            if (aligned != originalText)
            {
                replacements.Add((token, aligned));
            }
        }

        string? alignedEnd =
            endText.ReplaceRawStringIndentation(
                precedingLineBreak: null,
                followingCharacter: null,
                oldIndentation,
                newIndentation,
                context.CancellationToken
            );

        if (alignedEnd is null)
        {
            return;
        }

        foreach ((SyntaxToken token, string aligned) in replacements)
        {
            _ = context.WriteTokenText(token, aligned);
        }

        _ = context.WriteTokenText(end, alignedEnd);
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        InterpolatedStringExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            child.IsKind(SyntaxKind.Interpolation)
                ? (
                    parent,
                    parent.StringStartToken.IsKind(SyntaxKind.InterpolatedMultiLineRawStringStartToken)
                    && !context.IsLeading(parent)
                        ? 1u
                        : 0u
                )
                : context.GetDefaultChildBaseline(parent, child)
        );
}
