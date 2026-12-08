using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats enum-owned header, attribute exterior, body, comma and terminator boundaries.</summary>
/// <example>With default options and baseline zero:
/// <code>
/// // Before:
/// enum E
/// { A, B }
/// // After:
/// enum E
/// {
///     A,
///     B
/// }
/// // Before and after (unchanged):
/// enum E { A, B, C }
/// </code></example>
internal sealed class EnumDeclarationFormatter : SyntaxFormatter<EnumDeclarationSyntax>
{
    internal static EnumDeclarationFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(EnumDeclarationSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        EnumDeclarationSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.EnumKeyword) => InlineSeparator.Space,
            _ when left.Is(node.Identifier) => InlineSeparator.Space,
            _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
            _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when left.IsSeparatorOf(node.Members) => InlineSeparator.Space,
            _ when left.Is(node.CloseBraceToken) => InlineSeparator.None,
            _ when left.Is(node.BaseList) => InlineSeparator.Space,
            _ when right.Is(node.CloseBraceToken) => InlineSeparator.Space,
            _ when right.IsSeparatorOf(node.Members) => InlineSeparator.None,
            _ when right.Is(node.EnumKeyword) => InlineSeparator.Space,
            _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
            _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ => null
        };

    protected override void Join(EnumDeclarationSyntax node, FormatContext context)
    {
        for (int index = 0; index < node.Members.SeparatorCount; index++)
        {
            _ = context.JoinWhitespaceOnly(
                node.Members[index],
                node.Members.GetSeparator(index),
                InlineSeparator.None
            );
        }
    }

    protected override void ReformatLayout(EnumDeclarationSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        SyntaxToken first = context.GetFirstHeaderToken(node);
        SyntaxToken last = node.GetLastToken();
        bool preserveMultiline = context.WillBeMultilineByDirectParts(node, first, last, includeWidth: true);

        bool? baseStaysMultiline =
            node.BaseList is { } list
                ? context.WillBeMultiline(list, includeWidth: false)
                : null;

        ReformatStructure(node, context, indent, baseStaysMultiline, preserveMultiline);

        bool expandForWidth =
            ExceedsCompactThreshold(node, context, first)
            || context.IsMaxLineLengthExceeded(node.OpenBraceToken, node);

        bool bodyChanged = ReformatBody(node, context, indent, expandForWidth);
        bool baseChanged = ReformatBasePlacement(node, context, indent, baseStaysMultiline, forWidth: true);

        bool identifierChanged =
            context.OnSameLine(node.EnumKeyword, node.Identifier)
            && context.IsMaxLineLengthExceeded(node.Identifier, node)
            && !context.FollowsNarrowLeftPart(node.Identifier)
            && context.ReformatBoundary(
                node.EnumKeyword,
                node.Identifier,
                BoundaryLayout.Structural(indent + 1, true)
            );

        bool prefixChanged =
            context.ReformatHeaderPrefixForWidth(
                node,
                [.. node.Modifiers, node.EnumKeyword],
                node.Identifier,
                indent + 1
            );

        if (bodyChanged
            || baseChanged
            || identifierChanged
            || prefixChanged
        )
        {
            ReformatStructure(node, context, indent, baseStaysMultiline);
        }
    }

    private static void ReformatStructure(
        EnumDeclarationSyntax node,
        FormatContext context,
        uint indent,
        bool? baseStaysMultiline,
        bool preserveMultiline = false
    )
    {
        _ = context.ReformatBoundaries(
            [
                .. node.Modifiers,
                node.EnumKeyword,
                node.Identifier
            ],
            BoundaryLayout.Structural(indent + 1, false)
        );

        _ = ReformatBasePlacement(node, context, indent, baseStaysMultiline);
        _ = ReformatBody(node, context, indent, preserveMultiline);
        _ = context.ReformatAttributeSequence(node, indent);
    }

    private static bool ExceedsCompactThreshold(EnumDeclarationSyntax node, FormatContext context, SyntaxToken first)
    {
        SyntaxToken last =
            node.SemicolonToken.RawKind != 0
                ? node.SemicolonToken
                : node.CloseBraceToken;

        if (node.Members.Count == 0
            || context.HasBreakBetweenDirectParts(node, first, last)
        )
        {
            return false;
        }

        if (node.Members.Count > 3)
        {
            return true;
        }

        foreach (AttributeListSyntax list in node.AttributeLists)
        {
            if (context.OnSameLine(list.OpenBracketToken, first))
            {
                first = list.OpenBracketToken;
                break;
            }
        }

        return context.IsSyntaxWidthExceeded(first, last, 50);
    }

    private static bool ReformatBasePlacement(
        EnumDeclarationSyntax node,
        FormatContext context,
        uint indent,
        bool? baseStaysMultiline,
        bool forWidth = false
    )
    {
        if (node.BaseList is not { } list)
        {
            return false;
        }

        bool trailingColon =
            context.OnSameLine(node.Identifier, list.ColonToken)
            && context.GetTrailingTrivia(list.ColonToken)
                .Any(GapTable.ContainsLineBreak);

        bool headerMultiline =
            !context.OnSameLine(
                context.GetFirstHeaderToken(node),
                node.Identifier
            );

        bool required =
            !trailingColon
            && (
                headerMultiline
                || baseStaysMultiline == true
                || (
                    forWidth
                    && context.IsMaxLineLengthExceeded(list.ColonToken, node)
                )
            );

        return context.ReformatBoundary(
            node.Identifier,
            list,
            BoundaryLayout.Structural(indent + (headerMultiline ? 2u : 1u), required)
        );
    }

    private static bool ReformatBody(
        EnumDeclarationSyntax node,
        FormatContext context,
        uint indent,
        bool forceExpansion
    )
    {
        bool bodyMultiline = context.SpansLines(node.OpenBraceToken, node.CloseBraceToken);

        bool expanded =
            forceExpansion
            || context.HasBreakBetweenDirectParts(
                node,
                context.GetFirstHeaderToken(node),
                node.GetLastToken()
            );

        bool changed =
            context.ReformatBoundary(
                node.BaseList?.AsSyntaxNodeOrToken()
                ?? node.Identifier,
                node.OpenBraceToken,
                BoundaryLayout.Structural(indent, expanded)
            );

        changed |=
            node.Members.Count == 0
                ? context.ReformatBoundary(
                    node.OpenBraceToken,
                    node.CloseBraceToken,
                    BoundaryLayout.EmptyBlock(indent, indent + 1, bodyMultiline)
                )
                : context.ReformatSeparatedList(
                    node.OpenBraceToken,
                    node.Members.GetWithSeparators(),
                    node.CloseBraceToken,
                    indent,
                    expanded
                );

        if (node.SemicolonToken.RawKind != 0)
        {
            changed |=
                context.ReformatBoundary(
                    node.CloseBraceToken,
                    node.SemicolonToken,
                    BoundaryLayout.Structural(indent, false)
                );
        }

        return changed;
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        EnumDeclarationSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        TypeDeclarationLayout.GetChildBaseline(parent, child, context);
}
