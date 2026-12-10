using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Places the pattern, when clause and colon like control-flow parentheses, with <c>case</c> as the.</summary>
/// <example>With label level 3 and default options:
/// <code>
/// // Before:
///             case > 0
///                 and &lt; 99 when value &gt; 9:
/// // After (Changed = true; the pattern interior is unchanged):
///             case
///                 &gt; 0
///                 and &lt; 99
///             when value &gt; 9:
/// // Before:
///             case int x when
///                 x &gt; 9:
/// // After (Changed = true; the when-clause interior is unchanged):
///             case int x
///             when
///                 x &gt; 9
///             :
/// </code>
/// With max_line_length = 43, <c>case int x when x &gt; 9 &amp;&amp; x &lt; 99:</c> at level 3 moves
/// <c>when x &gt; 9 &amp;&amp; x &lt; 99:</c> to its own line at level 3.
/// <c>case   int a  when a &gt; 99  :</c> is unchanged.
/// </example>
internal sealed class CasePatternSwitchLabelFormatter : SyntaxFormatter<CasePatternSwitchLabelSyntax>
{
    internal static CasePatternSwitchLabelFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(CasePatternSwitchLabelSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.Keyword) => InlineSeparator.Space,
                    _ when left.Is(node.WhenClause) => InlineSeparator.None,
                    _ when right.Is(node.WhenClause) => InlineSeparator.Space,
                    _ when right.Is(node.ColonToken) => InlineSeparator.None,
                    _ => null
                }
        );

    /// <summary>Joins the colon to the pattern or <c>when</c> clause; layout separates it again when required.</summary>
    protected override void Join(CasePatternSwitchLabelSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(
            (SyntaxNode?)node.WhenClause ?? node.Pattern,
            node.ColonToken,
            InlineSeparator.None
        );

    private const uint InlineWhenHeaderLengthThreshold = 50;

    protected override void ReformatLayout(CasePatternSwitchLabelSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        bool multilinePattern = context.WillBeMultiline(node.Pattern);

        bool separatePattern =
            multilinePattern
            || !context.OnSameLine(node.Keyword, node.Pattern);

        bool alignBareProperty =
            PropertyPatternClauseFormatter.StartsWithMultilinePropertyPattern(node.Pattern, context)
            || (
                context.Options.DotnetFormatCompatibility
                && PropertyPatternClauseFormatter.IsBarePropertyPattern(node.Pattern)
                && !context.OnSameLine(node.Keyword, node.Pattern)
            );

        _ = context.ReformatBoundary(
            node.Keyword,
            node.Pattern,
            BoundaryLayout.Structural(
                alignBareProperty ? indent : indent + 1,
                breakRequired: multilinePattern
            )
        );

        bool separateColon = separatePattern;

        if (node.WhenClause is { } whenClause)
        {
            SyntaxToken whenLast = whenClause.GetLastToken();

            bool whenBreaks =
                separatePattern
                || context.WillBeMultiline(whenClause, includeWidth: false)
                || (
                    context.OnSameLine(node.Pattern, whenClause)
                    && (
                        (
                            context.OnSameLine(node.Keyword, whenLast)
                            && context.IsSyntaxWidthExceeded(
                                node.Keyword,
                                whenLast,
                                InlineWhenHeaderLengthThreshold
                            )
                        )
                        || context.IsMaxLineLengthExceeded(whenClause.WhenKeyword)
                    )
                );

            _ = context.ReformatBoundary(
                node.Pattern,
                whenClause,
                BoundaryLayout.Structural(indent, breakRequired: whenBreaks)
            );

            separateColon = context.WillBeMultiline(whenClause);
        }

        SyntaxNode beforeColon = (SyntaxNode?)node.WhenClause ?? node.Pattern;

        _ = context.ReformatBoundary(
            beforeColon,
            node.ColonToken,
            BoundaryLayout.Structural(indent, breakRequired: separateColon)
        );
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        CasePatternSwitchLabelSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() is SyntaxKind.ColonToken or SyntaxKind.WhenClause
        || (
            context.Options.DotnetFormatCompatibility
            && child.Is(parent.Pattern)
            && context.IsLineLeading(child)
            && PropertyPatternClauseFormatter.IsBarePropertyPattern(parent.Pattern)
        )
            ? (parent, 0u)
            : context.GetDefaultChildBaseline(parent, child);
}
