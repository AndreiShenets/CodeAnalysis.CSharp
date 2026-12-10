using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of unary pattern syntax.</summary>
/// <example>At baseline 2 with default options:
/// <code>
/// // Before:
///         bool a = o is not
///             null;
/// // After:
///         bool a = o is not null;
/// // Before:
///         return o is not // keep
///         int;
/// // After (Changed = true; the comment protects the separation):
///         return o is not // keep
///             int;
/// </code></example>
internal sealed class UnaryPatternFormatter : SyntaxFormatter<UnaryPatternSyntax>
{
    internal static UnaryPatternFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(UnaryPatternSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.OperatorToken) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(UnaryPatternSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.OperatorToken, node.Pattern, InlineSeparator.Space);

    protected override void ReformatLayout(UnaryPatternSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);

        bool breakBeforeProperty =
            PropertyPatternClauseFormatter.StartsWithMultilinePropertyPattern(node.Pattern, context);

        if (breakBeforeProperty
            || (
                context.Options.DotnetFormatCompatibility
                && PropertyPatternClauseFormatter.IsBarePropertyPattern(node.Pattern)
                && !context.OnSameLine(node.OperatorToken, node.Pattern)
            )
        )
        {
            _ = context.ReformatBoundary(
                node.OperatorToken,
                node.Pattern,
                BoundaryLayout.Structural(indentCount, breakRequired: breakBeforeProperty)
            );

            return;
        }

        _ = context.ReformatUnaryOperandBoundary(
            node.OperatorToken,
            node.Pattern,
            indentCount
        );
    }

    protected override bool WillBeMultiline(UnaryPatternSyntax node, FormatContext context, bool includeWidth) =>
        context.StaysSeparated(node.OperatorToken, node.Pattern)
        || context.WillBeMultiline(node.Pattern, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        UnaryPatternSyntax parent,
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
