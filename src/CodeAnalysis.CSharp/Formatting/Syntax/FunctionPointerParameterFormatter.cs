using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of function pointer parameter syntax.</summary>
/// <example>At entry level 2 and max_line_length = 55:
/// <code><![CDATA[
/// // Before:
///         ref
///
///         int,
///         in System.Tuple<
///                 int
///             >,
///         ref readonly System.Threading.CancellationToken,
/// // After:
///         ref
///             int,
///         in
///             System.Tuple<
///                 int
///             >,
///         ref readonly
///             System.Threading.CancellationToken,
/// // Before and after (unchanged):
///         ref  int
/// ]]></code></example>
internal sealed class FunctionPointerParameterFormatter : SyntaxFormatter<FunctionPointerParameterSyntax>
{
    internal static FunctionPointerParameterFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(FunctionPointerParameterSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(FunctionPointerParameterSyntax node, FormatContext context)
    {
        if (node.Modifiers.Count == 0)
        {
            return;
        }

        uint indentCount = context.GetBaseline(node) + 1;
        List<SyntaxNodeOrToken> parts = GetParts(node);
        bool typeMultiline = context.WillBeMultiline(node.Type);

        _ = context.ReformatBoundaries(
            parts,
            BoundaryLayout.Attached(indentCount, breakRequired: false)
        );

        if (typeMultiline)
        {
            _ = context.ReformatBoundary(
                node.Modifiers[node.Modifiers.Count - 1],
                node.Type,
                BoundaryLayout.Attached(indentCount, breakRequired: true)
            );
        }

        if (context.IsLeading(node))
        {
            _ = context.ReformatEntryPartsForWidth(parts, indentCount);
        }
    }

    protected override bool WillBeMultiline(
        FunctionPointerParameterSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.IsMultilineByDefault(node, includeWidth);

    private static List<SyntaxNodeOrToken> GetParts(FunctionPointerParameterSyntax node)
    {
        List<SyntaxNodeOrToken> parts = [];

        foreach (SyntaxToken modifier in node.Modifiers)
        {
            parts.Add(modifier);
        }

        parts.Add(node.Type);

        return parts;
    }
}
