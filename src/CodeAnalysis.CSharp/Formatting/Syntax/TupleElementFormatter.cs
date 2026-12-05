using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of tuple element syntax.</summary>
/// <example>At element level 2 and max_line_length = 48:
/// <code><![CDATA[
/// // Before:
///         int
///
///         First,
///         System.Tuple<
///             int
///         > Second,
///         System.Threading.CancellationToken Token,
/// // After:
///         int
///             First,
///         System.Tuple<
///             int
///         >
///             Second,
///         System.Threading.CancellationToken
///             Token,
/// // Before and after (unchanged):
///         int  Count
/// ]]></code></example>
internal sealed class TupleElementFormatter : SyntaxFormatter<TupleElementSyntax>
{
    internal static TupleElementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(TupleElementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.Type) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(TupleElementSyntax node, FormatContext context)
    {
        if (node.Identifier.RawKind == 0)
        {
            return;
        }

        uint indentCount = context.GetBaseline(node) + 1;
        bool typeMultiline = context.WillBeMultiline(node.Type);
        bool typeJoins = context.WillJoinToOneLine(node.Type);

        _ = context.ReformatBoundary(
            node.Type,
            node.Identifier,
            BoundaryLayout.Attached(indentCount, breakRequired: typeMultiline)
        );

        if (context.IsLeading(node))
        {
            _ = context.ReformatEntryPartsForWidth([node.Type, node.Identifier], indentCount, typeJoins ? node.Type : null);
        }
    }

    protected override bool WillBeMultiline(TupleElementSyntax node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDefault(node, includeWidth);
}
