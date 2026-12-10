using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of subpattern syntax.</summary>
/// <example>At baseline 4 with four-space indentation:
/// <code>
/// // Before:
///                 A:1
/// // After:
///                 A: 1
/// // Before:
///                 Inner:
///
///                     { A: 2 }
/// // After:
///                 Inner: { A: 2 }
/// // Before and after (unchanged: the comment protects the break):
///                 A: // keep
///                     3
/// </code></example>
internal sealed class SubpatternFormatter : SyntaxFormatter<SubpatternSyntax>
{
    internal static SubpatternFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(SubpatternSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.NameColon) => InlineSeparator.Space,
                    _ when left.Is(node.ExpressionColon) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(SubpatternSyntax node, FormatContext context)
    {
        if (node.ExpressionColon is not { } expressionColon)
        {
            return;
        }

        SyntaxToken colon = expressionColon.ColonToken;
        SyntaxToken patternStart = node.Pattern.GetFirstToken();

        if (context.GetTrailingTrivia(colon).Count == 0
            && context.GetLeadingTrivia(patternStart).Count == 0
        )
        {
            _ = context.SetInlineSeparator(colon, patternStart, InlineSeparator.Space);
        }
        else
        {
            _ = context.JoinWhitespaceOnly(colon, node.Pattern, InlineSeparator.Space);
        }
    }

    protected override void ReformatLayout(SubpatternSyntax node, FormatContext context)
    {
        if (node.ExpressionColon is not { } expressionColon)
        {
            return;
        }

        uint indentCount = context.GetBaseline(node);

        bool breakBeforeProperty =
            PropertyPatternClauseFormatter.StartsWithMultilinePropertyPattern(node.Pattern, context);

        bool alignBareProperty =
            breakBeforeProperty
            || (
                context.Options.DotnetFormatCompatibility
                && PropertyPatternClauseFormatter.IsBarePropertyPattern(node.Pattern)
                && !context.OnSameLine(expressionColon, node.Pattern)
            );

        _ = context.ReformatBoundary(
            expressionColon,
            node.Pattern,
            BoundaryLayout.Structural(
                alignBareProperty
                    ? indentCount
                    : indentCount + 1,
                breakRequired: breakBeforeProperty
            )
        );
    }

    protected override bool WillBeMultiline(SubpatternSyntax node, FormatContext context, bool includeWidth) =>
        (
            node.ExpressionColon is { } expressionColon
            && (
                context.WillBeMultiline(expressionColon, includeWidth)
                || context.StaysSeparated(expressionColon.ColonToken, node.Pattern)
            )
        )
        || context.WillBeMultiline(node.Pattern, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        SubpatternSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.Options.DotnetFormatCompatibility
        && child.Is(parent.Pattern)
        && context.IsLineLeading(child)
        && PropertyPatternClauseFormatter.IsBarePropertyPattern(parent.Pattern)
            ? (parent, 0u)
            : context.GetDefaultChildBaseline(parent, child);
}
