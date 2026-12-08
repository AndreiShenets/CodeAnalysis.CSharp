using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="ParameterSyntax"/>.</summary>
/// <example>At parameter baseline 2 with default options and max_line_length = 40:
/// <code><![CDATA[
/// // Before:
/// class C
/// {
///     void M(
///         ref
///     int value,
///         [In] ref
///
///     int other,
///         ref System.Collections.Generic.List<int> valueName
///     )
///     { }
/// }
/// // After:
/// class C
/// {
///     void M(
///         ref
///             int value,
///         [In]
///         ref
///             int other,
///         ref System.Collections.Generic.List<int>
///             valueName
///     )
///     { }
/// }
/// ]]></code>
/// The last parameter keeps its type after <c>ref</c>, which is not wider than one indentation level.</example>
internal sealed class ParameterFormatter : SyntaxFormatter<ParameterSyntax>
{
    internal static ParameterFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ParameterSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    protected override void Join(ParameterSyntax node, FormatContext context)
    {
        if (node.Default is { } initializer
            && AccessAndCreationQueries.CanJoinLoneEquals(context, initializer)
        )
        {
            _ = context.JoinWhitespaceOnly(
                context.PreviousToken(initializer.EqualsToken),
                initializer,
                InlineSeparator.Space
            );
        }
    }

    protected override void ReformatLayout(ParameterSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        bool typeMultiline =
            node.Type is { } type
            && context.WillBeMultiline(type);

        List<SyntaxNodeOrToken> header = GetHeaderParts(node);
        List<SyntaxNodeOrToken> parts = [.. header];

        if (node.Default is not null)
        {
            parts.Add(node.Default);
        }

        _ = context.ReformatBoundaries(
            parts,
            BoundaryLayout.Attached(indent + 1, breakRequired: false)
        );

        if (typeMultiline && node.Type is { } multilineType)
        {
            List<SyntaxNodeOrToken> separated = [];

            if (node.Modifiers.Count > 0)
            {
                separated.Add(node.Modifiers.Last());
            }

            separated.Add(multilineType);

            if (!node.Identifier.Span.IsEmpty)
            {
                separated.Add(node.Identifier);
            }

            _ = context.ReformatBoundaries(
                separated,
                BoundaryLayout.Attached(indent + 1, breakRequired: true)
            );
        }

        bool leading = context.IsLeading(node);

        if (node.AttributeLists.Count > 0)
        {
            bool splitForWidth = context.WillSplitAttributeSequence(node, includeWidth: true, requireLeading: true);

            ReformatAttributeExterior(node, context, indent, splitForWidth);
        }

        if (leading
            && !FitsAfterDefaultSplit(node, context, header, indent)
        )
        {
            _ = context.ReformatHeaderPartsForWidth(node, () => header, indent);
        }
    }

    protected override bool WillBeMultiline(ParameterSyntax node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDirectParts(node, includeWidth)
        || context.WillSplitAttributeSequence(node, includeWidth, requireLeading: true);

    private static void ReformatAttributeExterior(
        ParameterSyntax node,
        FormatContext context,
        uint indent,
        bool splitForWidth
    )
    {
        SyntaxToken following = context.NextToken(node.AttributeLists.Last().CloseBracketToken);
        List<SyntaxNodeOrToken> parts = [.. node.AttributeLists, following];

        _ = context.ReformatBoundaries(
            parts,
            BoundaryLayout.Attached(indent, breakRequired: false)
        );

        bool remainderMultiline = !context.OnSameLine(following, node.GetLastToken());

        _ = context.NormalizeAttributeSequence(
            node,
            indent,
            remainderMultiline || splitForWidth
        );
    }

    private static bool FitsAfterDefaultSplit(
        ParameterSyntax node,
        FormatContext context,
        List<SyntaxNodeOrToken> header,
        uint indent
    )
    {
        if (node.Default is not { } initializer
            || header.Count == 0
        )
        {
            return false;
        }

        uint lineIndent =
            context.OnSameLine(context.FirstToken(header[0]), node.Identifier)
                ? indent
                : indent + 1;

        return context.FitsAfterValueSplit(initializer, node, node.Identifier, lineIndent);
    }

    private static List<SyntaxNodeOrToken> GetHeaderParts(ParameterSyntax node)
    {
        List<SyntaxNodeOrToken> parts = [.. node.Modifiers];

        if (node.Type is { } type)
        {
            parts.Add(type);
        }

        if (!node.Identifier.Span.IsEmpty)
        {
            parts.Add(node.Identifier);
        }

        return parts;
    }

    private static InlineSeparator? InlineSeparatorFor(
        ParameterSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Type) => InlineSeparator.Space,
            _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when left.Is(node.Identifier) => InlineSeparator.Space,
            _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when right.Is(node.Type) => InlineSeparator.Space,
            _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
            _ => null
        };
}
