using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="ParameterListSyntax"/>.</summary>
/// <example>
/// Four-space indentation, <c>indentCount = 1</c>, and <c>max_line_length = 35</c>:
/// <code>
/// // Before:
/// class C
/// {
///     void M(int first, int second) { }
/// }
/// // After replacing the list (Changed = true; body placement belongs to the method):
/// class C
/// {
///     void M(
///         int first,
///         int second
///     ) { }
/// }
/// </code>
/// </example>
internal sealed class ParameterListFormatter : SyntaxFormatter<ParameterListSyntax>
{
    internal static ParameterListFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ParameterListSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    protected override void Join(ParameterListSyntax node, FormatContext context)
    {
        if (node.Parameters.Count == 0)
        {
            _ = context.JoinWhitespaceOnly(node.OpenParenToken, node.CloseParenToken, InlineSeparator.None);

            return;
        }

        context.JoinListCommas(node.Parameters);
    }

    protected override void ReformatLayout(ParameterListSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        bool expanded =
            context.IsAuthoredMultiline(
                node.OpenParenToken,
                node.Parameters.GetWithSeparators(),
                node.CloseParenToken
            );

        if (node.Parameters.Count == 0)
        {
            expanded = !context.OnSameLine(node.OpenParenToken, node.CloseParenToken);
        }

        _ = context.ReformatSeparatedList(
            node.OpenParenToken,
            node.Parameters.GetWithSeparators(),
            node.CloseParenToken,
            indent,
            expanded
        );

        if (!expanded
            && node.Parameters.Count > 0
            && WillChop(node, context, includeWidth: true)
        )
        {
            _ = context.ReformatSeparatedList(
                node.OpenParenToken,
                node.Parameters.GetWithSeparators(),
                node.CloseParenToken,
                indent,
                expanded: true
            );
        }
    }

    protected override bool WillBeMultiline(ParameterListSyntax node, FormatContext context, bool includeWidth) =>
        node.Parameters.Count == 0
            ? context.StaysSeparated(node.OpenParenToken, node.CloseParenToken)
            :
                context.IsAuthoredMultiline(
                    node.OpenParenToken,
                    node.Parameters.GetWithSeparators(),
                    node.CloseParenToken,
                    includeWidth
                )
                || WillChop(node, context, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ParameterListSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            child.Kind() switch
            {
                SyntaxKind.CloseParenToken => (parent, 0u),
                SyntaxKind.CommaToken => (parent, 1u),
                _ => context.GetDefaultChildBaseline(parent, child)
            }
        );

    // A line that fits through a following arrow does not chop: the expression moves below the arrow, or the clause
    // moves intact below the header.
    private static bool WillChop(ParameterListSyntax node, FormatContext context, bool includeWidth)
    {
        if (!includeWidth)
        {
            return false;
        }

        ArrowExpressionClauseSyntax? expressionBody =
            node.Parent switch
            {
                BaseMethodDeclarationSyntax method => method.ExpressionBody,
                LocalFunctionStatementSyntax function => function.ExpressionBody,
                _ => null
            };

        return expressionBody is not null
            && context.OnSameLine(node.OpenParenToken, expressionBody.ArrowToken)
                ? context.IsMaxLineLengthExceeded(node.OpenParenToken, context.Root, expressionBody.ArrowToken)
                : context.IsMaxLineLengthExceeded(node.OpenParenToken);
    }

    private static InlineSeparator? InlineSeparatorFor(
        ParameterListSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
            _ when left.IsIn(node.Parameters) => InlineSeparator.None,
            _ when left.IsSeparatorOf(node.Parameters) => InlineSeparator.Space,
            _ => null
        };
}
