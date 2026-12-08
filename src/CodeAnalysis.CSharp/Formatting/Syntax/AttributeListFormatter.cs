using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Normalizes owned boundaries, then expands a still-compact list exceeding the configured width.</summary>
/// <example>With max_line_length = 40 after root placement:
/// <code>
/// // Before:
/// [assembly: System.CLSCompliant(true), System.Reflection.AssemblyTitle("")]
/// // After:
/// [assembly:
///     System.CLSCompliant(true),
///     System.Reflection.AssemblyTitle("")
/// ]
/// // Before and after (unchanged: the compact line fits):
/// [assembly: System.CLSCompliant(true)]
/// </code></example>
internal sealed class AttributeListFormatter : SyntaxFormatter<AttributeListSyntax>
{
    internal static AttributeListFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(AttributeListSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        AttributeListSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.OpenBracketToken) => InlineSeparator.None,
            _ when left.IsIn(node.Attributes) => InlineSeparator.None,
            _ when left.Is(node.Target) => InlineSeparator.Space,
            _ when left.IsSeparatorOf(node.Attributes) => InlineSeparator.Space,
            _ => null
        };

    protected override void Join(AttributeListSyntax node, FormatContext context) =>
        context.JoinListCommas(node.Attributes);

    protected override void ReformatLayout(AttributeListSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        bool hugSingle = CanHugSingleAttribute(node, context);

        bool authoredMultiline =
            !hugSingle
            && context.IsMultilineByDirectParts(node, includeWidth: true);

        Normalize(node, context, indent, authoredMultiline, hugSingle);

        bool exceeded =
            !hugSingle
            && context.OnSameLine(node.OpenBracketToken, node.CloseBracketToken)
            && context.IsMaxLineLengthExceeded(node.OpenBracketToken, node);

        if (exceeded)
        {
            Normalize(node, context, indent, expanded: true, hugSingle: false);
        }
    }

    private static void Normalize(
        AttributeListSyntax node,
        FormatContext context,
        uint indent,
        bool expanded,
        bool hugSingle
    )
    {
        if (NormalizeOnce(node, context, indent, expanded))
        {
            _ = NormalizeOnce(
                node,
                context,
                indent,
                expanded
                || (
                    !hugSingle
                    && context.WillBeMultiline(node, includeWidth: false)
                )
            );
        }
    }

    private static bool CanHugSingleAttribute(AttributeListSyntax node, FormatContext context)
    {
        if (node.Attributes.Count != 1)
        {
            return false;
        }

        AttributeSyntax attribute = node.Attributes[0];

        if (attribute.ArgumentList is not { } argumentList
            || (
                argumentList.Arguments.Count == 0
                && context.OnSameLine(argumentList.OpenParenToken, argumentList.CloseParenToken)
            )
        )
        {
            return false;
        }

        SyntaxNodeOrToken beforeAttribute =
            node.Target is { } target
                ? target
                : node.OpenBracketToken;

        return
            (
                node.Target is null
                || context.OnSameLine(node.OpenBracketToken, node.Target.ColonToken)
            )
            && context.OnSameLine(beforeAttribute, attribute)
            && context.OnSameLine(attribute.Name, argumentList)
            && !context.WillBeMultiline(attribute.Name, includeWidth: false)
            && context.OnSameLine(attribute, node.CloseBracketToken);
    }

    private static bool NormalizeOnce(AttributeListSyntax node, FormatContext context, uint indent, bool expanded)
    {
        SyntaxNodeOrToken previous = node.OpenBracketToken;
        uint entryIndent = indent + GetEntryOffset(node, context);
        bool changed = false;

        if (node.Target is { } target)
        {
            changed =
                context.ReformatBoundary(
                    previous,
                    target,
                    BoundaryLayout.Structural(indent + 1, false)
                );

            previous = target;
        }

        foreach (SyntaxNodeOrToken part in node.Attributes.GetWithSeparators())
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            changed |=
                context.ReformatBoundary(
                    previous,
                    part,
                    BoundaryLayout.Structural(entryIndent, expanded && part.IsNode)
                );

            previous = part;
        }

        return
            context.ReformatBoundary(
                previous,
                node.CloseBracketToken,
                BoundaryLayout.Structural(indent, expanded)
                    .WithCommentIndent(indent + 1)
            )
            || changed;
    }

    private static uint GetEntryOffset(AttributeListSyntax node, FormatContext context) =>
        node.Target is { } target
        && !context.OnSameLine(node.OpenBracketToken, target.Identifier)
            ? 2u
            : 1u;

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        AttributeListSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() switch
        {
            SyntaxKind.CloseBracketToken => (parent, 0u),
            SyntaxKind.AttributeTargetSpecifier => (parent, context.IsLineLeading(child) ? 1u : 0u),

            SyntaxKind.Attribute =>
                (
                    parent,
                    CanHugSingleAttribute(parent, context)
                        ? 0u
                        : GetEntryOffset(parent, context)
                ),

            SyntaxKind.CommaToken => (parent, GetEntryOffset(parent, context)),
            _ => context.GetDefaultChildBaseline(parent, child)
        };
}
