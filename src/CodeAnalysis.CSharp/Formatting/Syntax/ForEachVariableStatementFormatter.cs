using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Places the deconstruction foreach statement's keywords, parentheses, header sections and body using the.</summary>
/// <example>With statement level 2 and default options:
/// <code>
/// // Before:
///         foreach (var (key, value)
///             in pairs) continue;
/// // After:
///         foreach (
///             var (key, value)
///             in pairs
///         )
///             continue;
/// </code>
/// </example>
internal sealed class ForEachVariableStatementFormatter
    : SyntaxFormatter<ForEachVariableStatementSyntax>
{
    internal static ForEachVariableStatementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ForEachVariableStatementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.ForEachKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                    _ when left.Is(node.Variable) => InlineSeparator.Space,
                    _ when left.Is(node.InKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.Expression) => InlineSeparator.None,
                    _ when left.Is(node.CloseParenToken) => InlineSeparator.Space,
                    _ when left.Is(node.AwaitKeyword) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(ForEachVariableStatementSyntax node, FormatContext context) =>
        StatementsQueries.JoinForEach(node, context, [node.Variable]);

    protected override void ReformatLayout(ForEachVariableStatementSyntax node, FormatContext context) =>
        StatementsQueries.ReformatForEach(node, context, [node.Variable]);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ForEachVariableStatementSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.ApplyGuardedParentheses(
            parent,
            child,
            parent.ForEachKeyword,
            parent.OpenParenToken,
            parent.CloseParenToken,
            child.Kind() switch
            {
                SyntaxKind.OpenParenToken
                or SyntaxKind.CloseParenToken
                    => (parent, 0u),

                SyntaxKind.RefType or SyntaxKind.ScopedType => (parent, context.IsLineLeading(child) ? 1u : 0u),

                _
                    when
                        child == parent.Expression
                        && !context.IsLineLeading(child)
                        && context.IsLineLeading(parent.InKeyword)
                    => (parent.InKeyword, 0u),

                _ => context.GetDefaultChildBaseline(parent, child)
            },
            parent.AwaitKeyword
        );
}
