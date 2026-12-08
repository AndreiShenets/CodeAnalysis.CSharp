using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="VariableDeclaratorSyntax"/>.</summary>
/// <example>At declarator baseline 1 with four-space indentation:
/// <code>
/// // Before:
/// class C
/// {
///     int Value
///
/// = 1;
/// }
/// // After:
/// class C
/// {
///     int Value
///         = 1;
/// }
/// </code></example>
internal sealed class VariableDeclaratorFormatter : SyntaxFormatter<VariableDeclaratorSyntax>
{
    internal static VariableDeclaratorFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(VariableDeclaratorSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    protected override void Join(VariableDeclaratorSyntax node, FormatContext context)
    {
        if (node.ArgumentList is { } arguments)
        {
            _ = context.JoinWhitespaceOnly(node.Identifier, arguments, InlineSeparator.None);
        }

        if (node.Initializer is { } initializer
            && AccessAndCreationQueries.CanJoinLoneEquals(context, initializer.EqualsToken)
        )
        {
            _ = context.JoinWhitespaceOnly(node.Identifier, initializer, InlineSeparator.Space);
        }
    }

    protected override void ReformatLayout(VariableDeclaratorSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node) + 1;

        if (((SyntaxNode?)node.ArgumentList ?? node.Initializer) is { } child)
        {
            _ = context.ReformatBoundary(
                node.Identifier,
                child,
                BoundaryLayout.Structural(indent, breakRequired: false)
            );
        }
    }

    private static InlineSeparator? InlineSeparatorFor(
        VariableDeclaratorSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when right.Is(node.Initializer) => InlineSeparator.Space,
            _ when right.Is(node.ArgumentList) => InlineSeparator.None,
            _ => null
        };
}
