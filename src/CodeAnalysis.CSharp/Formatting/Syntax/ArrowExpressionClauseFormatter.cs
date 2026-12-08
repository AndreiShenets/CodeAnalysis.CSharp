using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Formats only the arrow/expression boundary after the host establishes clause placement.
/// Joins a leading arrow across whitespace, supplies missing inline separation, and normalizes
/// expression starts before checking multiline shape and full-line width in the current context.
/// Child interiors and both host-owned exterior boundaries remain unchanged.
/// </summary>
/// <example>With default indentation and max_line_length = 16:
/// <code>
/// // Before:
/// class C
/// {
///     int M() =&gt; 0;
/// }
/// // After:
/// class C
/// {
///     int M() =&gt;
///         0;
/// }
/// // Before and after (unchanged: an authored leading arrow retains its inline expression):
/// class C
/// {
///     int M()
///         =&gt; 123456789;
/// }
/// </code></example>
internal sealed class ArrowExpressionClauseFormatter : SyntaxFormatter<ArrowExpressionClauseSyntax>
{
    internal static ArrowExpressionClauseFormatter Instance { get; } = new();

    /// <summary>A leading arrow joins its expression unless the expression requires its own leading line.</summary>
    protected override void Join(ArrowExpressionClauseSyntax node, FormatContext context)
    {
        if (context.IsLeading(node)
            && !context.RequiresLeadingLine(node.Expression)
        )
        {
            _ = context.JoinWhitespaceOnly(node.ArrowToken, node.Expression, InlineSeparator.Space);
        }
    }

    protected override void ReformatLayout(ArrowExpressionClauseSyntax node, FormatContext context)
    {
        bool leadingArrow = context.IsLeading(node);
        bool requiresLeadingLine = context.RequiresLeadingLine(node.Expression);

        if (leadingArrow && !requiresLeadingLine)
        {
            _ = context.JoinWhitespaceOnly(node.ArrowToken, node.Expression, InlineSeparator.Space);
        }

        uint continuationIndentCount = context.GetBaseline(node) + (leadingArrow ? 0u : 1u);

        bool expressionWillBeMultiline =
            !leadingArrow
            && context.WillBeMultiline(node.Expression);

        _ = context.ReformatBoundary(
            node.ArrowToken,
            node.Expression,
            BoundaryLayout.Structural(
                continuationIndentCount + (leadingArrow ? 1u : 0u),
                breakRequired: leadingArrow && requiresLeadingLine
            )
        );

        if (!leadingArrow
            && (
                !context.OnSameLine(node.ArrowToken, node.Expression)
                || expressionWillBeMultiline
                || context.IsMaxLineLengthExceeded(node.ArrowToken)
            )
        )
        {
            _ = context.ReformatBoundary(
                node.ArrowToken,
                node.Expression,
                BoundaryLayout.Structural(continuationIndentCount, breakRequired: true)
            );
        }
    }

    protected override void NormalizeInlineSpacing(ArrowExpressionClauseSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        ArrowExpressionClauseSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.ArrowToken) => InlineSeparator.Space,
            _ => null
        };
}
