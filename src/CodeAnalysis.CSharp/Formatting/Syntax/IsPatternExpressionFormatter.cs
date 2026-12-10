using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Places <c>is</c> as a leading part of its pattern at the expression baseline B. A whitespace-only
/// <c>is</c>/pattern break joins with one space, whether <c>is</c> trails or leads. When
/// <see cref="WillMoveIs"/> selects it, an inline <c>is</c> moves with the joined pattern to its own line at
/// B + 1. A leading <c>is</c> stays at B + 1 without gaps. Protective trivia after <c>is</c> keeps the
/// pattern on its own line at B + 1. Expression and pattern interiors stay with their owners.
/// </summary>
/// <example>At baseline 2 with default options:
/// <code>
/// // Before:
///         return person is {
///             Name: "A",
///             Age: &gt; 18
///         };
/// // After (with default asca_dotnet_format_compatibility = true):
///         return person is
///         {
///             Name: "A",
///             Age: &gt; 18
///         };
/// // Before:
///         return value is &gt; 0 and &lt; 10 or &gt; 100 and &lt; 200;
/// // After:
///         return value
///             is &gt; 0
///             and &lt; 10
///             or &gt; 100
///             and &lt; 200;
/// // Before:
///         return o is
///
///         not null;
/// // After:
///         return o is not null;
/// </code></example>
internal sealed class IsPatternExpressionFormatter : SyntaxFormatter<IsPatternExpressionSyntax>
{
    internal static IsPatternExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(IsPatternExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        IsPatternExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.IsKeyword) => InlineSeparator.Space,
            _ when left.Is(node.Expression) => InlineSeparator.Space,
            _ => null
        };

    protected override void Join(IsPatternExpressionSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.IsKeyword, node.Pattern, InlineSeparator.Space);

    protected override void ReformatLayout(IsPatternExpressionSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);
        bool isLeading = !context.OnSameLine(node.Expression, node.IsKeyword);

        bool moveIs =
            !isLeading
            && WillMoveIs(node, context, includeWidth: true);

        _ = context.ReformatBoundary(
            node.Expression,
            node.IsKeyword,
            BoundaryLayout.Structural(indentCount + 1, moveIs)
        );

        bool breakBeforeProperty =
            PropertyPatternClauseFormatter.StartsWithMultilinePropertyPattern(node.Pattern, context);

        bool alignBareProperty =
            breakBeforeProperty
            || (
                context.Options.DotnetFormatCompatibility
                && PropertyPatternClauseFormatter.IsBarePropertyPattern(node.Pattern)
                && !context.OnSameLine(node.IsKeyword, node.Pattern)
            );

        uint patternIndent;

        if (breakBeforeProperty
            && node.Pattern is BinaryPatternSyntax
        )
        {
            (SyntaxNodeOrToken source, uint offset) =
                PropertyPatternClauseFormatter.GetBinaryPropertyPatternBaseline(node.Pattern);

            patternIndent = context.GetBaseline(source) + offset;
        }
        else
        {
            patternIndent = alignBareProperty ? indentCount : indentCount + 1;
        }

        _ = context.ReformatBoundary(
            node.IsKeyword,
            node.Pattern,
            BoundaryLayout.Structural(patternIndent, breakRequired: breakBeforeProperty)
        );
    }

    protected override bool WillBeMultiline(IsPatternExpressionSyntax node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDirectParts(node, includeWidth)
        || WillMoveIs(node, context, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        IsPatternExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            child.Is(parent.Pattern)
                ? !context.IsLineLeading(child)
                    ? (context.GetLineLeadingToken(parent.IsKeyword), 0u)
                    : context.Options.DotnetFormatCompatibility
                        && PropertyPatternClauseFormatter.IsBarePropertyPattern(parent.Pattern)
                            ? (parent, 0u)
                            : context.Options.DotnetFormatCompatibility
                                && parent.Pattern is BinaryPatternSyntax
                                && PropertyPatternClauseFormatter.StartsWithBarePropertyPattern(parent.Pattern)
                                    ? (context.GetLineLeadingToken(parent.IsKeyword), 0u)
                                    : context.GetDefaultChildBaseline(parent, child)
                : context.GetDefaultChildBaseline(parent, child)
        );

    private const uint PatternTextLimit = 50;

    internal static bool WillMoveIsKeyword(IsPatternExpressionSyntax node, FormatContext context, bool includeWidth) =>
        !context.OnSameLine(node.Expression, node.IsKeyword)
        || WillMoveIs(node, context, includeWidth);

    private static bool WillMoveIs(IsPatternExpressionSyntax node, FormatContext context, bool includeWidth)
    {
        if (context.WillBeMultiline(node.Pattern, includeWidth))
        {
            if (TryGetDelimitedOpener(node.Pattern, context, includeWidth, out SyntaxToken opener))
            {
                return includeWidth
                    && context.IsMaxLineLengthExceeded(
                        node.IsKeyword,
                        context.Root,
                        opener,
                        includeRetainedBoundaryTrivia: true
                    )
                    && !context.FollowsNarrowLeftPart(node.IsKeyword);
            }

            return !context.WillBeContinuationOnlyMultiline(node.Pattern)
                || !context.FollowsNarrowLeftPart(node.IsKeyword);
        }

        return
            context.IsSyntaxWidthExceeded(
                node.Pattern.GetFirstToken(),
                node.Pattern.GetLastToken(),
                PatternTextLimit
            )
            || (
                includeWidth
                && context.IsMaxLineLengthExceeded(node.IsKeyword)
                && !context.FollowsNarrowLeftPart(node.IsKeyword)
            );
    }

    private static bool TryGetDelimitedOpener(
        PatternSyntax pattern,
        FormatContext context,
        bool includeWidth,
        out SyntaxToken opener
    )
    {
        while (pattern is UnaryPatternSyntax unary)
        {
            pattern = unary.Pattern;
        }

        switch (pattern)
        {
            case ParenthesizedPatternSyntax parenthesized:
                opener = parenthesized.OpenParenToken;

                return true;

            case ListPatternSyntax list:
                opener = list.OpenBracketToken;

                return true;

            case RecursivePatternSyntax recursive:
                if (recursive.PositionalPatternClause is { } positional
                    && (
                        recursive.PropertyPatternClause is null
                        || context.WillBeMultiline(positional, includeWidth)
                    )
                )
                {
                    opener = positional.OpenParenToken;

                    return true;
                }

                if (recursive.PropertyPatternClause is { } property)
                {
                    opener = property.OpenBraceToken;

                    return true;
                }

                opener = default;

                return false;

            default:
                opener = default;

                return false;
        }
    }
}
