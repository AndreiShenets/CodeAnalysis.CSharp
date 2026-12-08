using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of type parameter syntax.</summary>
/// <example>At entry baseline 1 with default options:
/// <code><![CDATA[
/// // Before:
/// interface I<
///     out
/// T,
///     [A] in
///
///             U
/// > { }
/// // After:
/// interface I<
///     out
///         T,
///     [A]
///     in
///         U
/// > { }
/// ]]></code>
/// An inline entry such as <c>record R&lt;[A] T&gt;(int First, int Second);</c> does not start its line, so
/// following parameter-list width never splits its attributes.</example>
internal sealed class TypeParameterFormatter : SyntaxFormatter<TypeParameterSyntax>
{
    internal static TypeParameterFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(TypeParameterSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.VarianceKeyword) => InlineSeparator.Space,
                    _ when right.Is(node.Identifier) => InlineSeparator.Space,
                    _ when right.Is(node.VarianceKeyword) => InlineSeparator.Space,
                    _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void ReformatLayout(TypeParameterSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);

        if (node.VarianceKeyword.RawKind != 0)
        {
            _ = context.ReformatBoundary(
                node.VarianceKeyword,
                node.Identifier,
                BoundaryLayout.Attached(indentCount + 1, breakRequired: false)
            );
        }

        if (node.AttributeLists.Count == 0)
        {
            return;
        }

        SyntaxToken following = context.NextToken(node.AttributeLists[node.AttributeLists.Count - 1].CloseBracketToken);
        List<SyntaxNodeOrToken> parts = [];

        foreach (AttributeListSyntax list in node.AttributeLists)
        {
            parts.Add(list);
        }

        parts.Add(following);

        _ = context.ReformatBoundaries(
            parts,
            BoundaryLayout.Attached(indentCount, breakRequired: false)
        );

        bool remainderMultiline = !context.OnSameLine(following, node.Identifier);

        bool splitForWidth =
            !remainderMultiline
            && context.WillSplitAttributeSequence(node, includeWidth: true, requireLeading: true);

        _ = context.NormalizeAttributeSequence(
            node,
            indentCount,
            remainderMultiline || splitForWidth
        );
    }

    protected override bool WillBeMultiline(TypeParameterSyntax node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDefault(node, includeWidth)
        || context.WillSplitAttributeSequence(node, includeWidth, requireLeading: true);
}
