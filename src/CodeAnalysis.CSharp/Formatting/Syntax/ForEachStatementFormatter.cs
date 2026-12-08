using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Places the foreach statement's keywords, parentheses, header sections and body using the shared foreach.</summary>
/// <example>With statement level 2 and default options:
/// <code>
/// // Before:
///         foreach (int
///             item in values) continue;
/// // After:
///         foreach (
///             int item
///             in values
///         )
///             continue;
/// </code>
/// </example>
internal sealed class ForEachStatementFormatter : SyntaxFormatter<ForEachStatementSyntax>
{
    internal static ForEachStatementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ForEachStatementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.ForEachKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                    _ when left.Is(node.Type) => InlineSeparator.Space,
                    _ when left.Is(node.Identifier) => InlineSeparator.Space,
                    _ when left.Is(node.InKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.Expression) => InlineSeparator.None,
                    _ when left.Is(node.CloseParenToken) => InlineSeparator.Space,
                    _ when left.Is(node.AwaitKeyword) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(ForEachStatementSyntax node, FormatContext context) =>
        StatementsQueries.JoinForEach(node, context, [node.Type, node.Identifier]);

    protected override void ReformatLayout(ForEachStatementSyntax node, FormatContext context) =>
        StatementsQueries.ReformatForEach(node, context, [node.Type, node.Identifier]);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ForEachStatementSyntax parent,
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

                SyntaxKind.IdentifierToken
                    when context.IsLineLeading(child)
                    => (parent.Type, 1u),

                _ => context.GetDefaultChildBaseline(parent, child)
            },
            parent.AwaitKeyword
        );
}
