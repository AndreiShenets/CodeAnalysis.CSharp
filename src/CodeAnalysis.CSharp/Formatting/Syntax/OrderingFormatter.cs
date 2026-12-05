using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of ordering syntax.</summary>
/// <example>With the ordering inline after <c>orderby</c> at baseline 3:
/// <code>
/// // Before:
/// orderby item
///
/// descending
/// // After:
/// orderby item
///     descending
/// </code>
/// With max_line_length = 40, <c>customer.LastVisitDate descending</c> at 16 spaces (49 characters) becomes
/// <c>customer.LastVisitDate</c> above <c>descending</c> one level in.
/// </example>
internal sealed class OrderingFormatter : SyntaxFormatter<OrderingSyntax>
{
    internal static OrderingFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(OrderingSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.Expression) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(OrderingSyntax node, FormatContext context)
    {
        SyntaxToken direction = node.AscendingOrDescendingKeyword;

        if (direction.RawKind == 0)
        {
            return;
        }

        bool breakRequired = context.IsMaxLineLengthExceeded(direction);

        _ = context.ReformatBoundary(
            node.Expression,
            direction,
            BoundaryLayout.Structural(context.GetBaseline(node) + 1, breakRequired)
        );
    }
}
