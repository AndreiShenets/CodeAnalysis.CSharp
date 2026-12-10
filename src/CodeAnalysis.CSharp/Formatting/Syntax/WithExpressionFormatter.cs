using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="WithExpressionSyntax"/>.</summary>
/// <example>At baseline 2:
/// <code>
/// // Before:
///         Create(
///             1
///         ) with { }
/// // After (with default asca_dotnet_format_compatibility = true):
///         Create(
///             1
///         )
///             with
///         { }
/// // Before:
///         Seed
///
///                 with { }
/// // After:
///         Seed
///             with
///         { }
/// // Before and after (unchanged):
///         seed with { A = 1 }
/// </code></example>
internal sealed class WithExpressionFormatter : SyntaxFormatter<WithExpressionSyntax>
{
    internal static WithExpressionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(WithExpressionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    protected override void ReformatLayout(WithExpressionSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        uint initializerIndent = indent;
        bool initializerMultiline = context.WillBeMultiline(node.Initializer);
        bool receiverMultiline = context.WillBeMultiline(node.Expression);

        if (receiverMultiline
            || !context.OnSameLine(node.Expression, node.WithKeyword)
        )
        {
            _ = context.ReformatBoundary(
                node.Expression,
                node.WithKeyword,
                BoundaryLayout.Structural(indent + 1, breakRequired: true)
            );

            if (!context.Options.DotnetFormatCompatibility)
            {
                initializerIndent = indent + 1;
            }
        }

        _ = context.ReformatInitializerPlacement(
            node,
            node.Initializer,
            initializerIndent,
            initializerMultiline || receiverMultiline
        );
    }

    protected override bool WillBeMultiline(WithExpressionSyntax node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDirectParts(node, includeWidth)
        || context.WillBeMultiline(node.Expression, includeWidth)
        || context.WillBeMultiline(node.Initializer, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        WithExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            child.Kind() switch
            {
                SyntaxKind.WithInitializerExpression
                    when
                        !context.Options.DotnetFormatCompatibility
                        && context.GetLineLeadingToken(parent.WithKeyword) == parent.WithKeyword
                    => (parent.WithKeyword, 0u),

                SyntaxKind.WithInitializerExpression => (parent, 0u),
                SyntaxKind.WithKeyword => (parent, context.IsLineLeading(child) ? 1u : 0u),
                _ => context.GetDefaultChildBaseline(parent, child)
            }
        );

    private static InlineSeparator? InlineSeparatorFor(
        WithExpressionSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Expression) => InlineSeparator.Space,
            _ when left.Is(node.WithKeyword) => InlineSeparator.Space,
            _ => null
        };
}
