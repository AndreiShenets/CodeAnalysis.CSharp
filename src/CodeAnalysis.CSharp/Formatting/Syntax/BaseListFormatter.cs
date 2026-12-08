using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Normalizes owned boundaries before width measurement. Chops more than two direct entries.</summary>
/// <example>At list baseline 1 with a leading colon and default options:
/// <code>
/// // Before:
/// interface I
///     : System.Collections.ICollection, System.ICloneable
/// { }
/// // After:
/// interface I
///     : System.Collections.ICollection,
///         System.ICloneable
/// { }
/// // Before and after (unchanged: the local span is exactly 50 characters):
/// interface J
///     : System.Collections.IList, System.IEquatable&lt;int&gt;
/// { }
/// </code></example>
internal sealed class BaseListFormatter : SyntaxFormatter<BaseListSyntax>
{
    internal static BaseListFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(BaseListSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        BaseListSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.ColonToken) => InlineSeparator.Space,
            _ when left.IsIn(node.Types) => InlineSeparator.None,
            _ when left.IsSeparatorOf(node.Types) => InlineSeparator.Space,
            _ => null
        };

    /// <summary>A leading colon joins its first entry; list commas join their entries.</summary>
    protected override void Join(BaseListSyntax node, FormatContext context)
    {
        if (context.IsLeading(node) && node.Types.Count > 0)
        {
            _ = context.JoinWhitespaceOnly(node.ColonToken, node.Types[0], InlineSeparator.Space);
        }

        context.JoinListCommas(node.Types);
    }

    protected override void ReformatLayout(BaseListSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node) + 1;
        bool chopped = RequiresChopping(node, context);

        Normalize(node, context, indent, chopped);

        if (!chopped && ExceedsWidth(node, context))
        {
            Normalize(node, context, indent, expanded: true);
        }
    }

    protected override bool WillBeMultiline(BaseListSyntax node, FormatContext context, bool includeWidth) =>
        RequiresChopping(node, context)
        || (includeWidth && ExceedsWidth(node, context));

    /// <summary>
    /// Tests the width-free chop triggers: more than two entries, a syntax width over 50, or an authored break at an
    /// owned boundary or inside an entry that will be multiline. A leading colon joins its first entry, so its break
    /// counts only when it stays separated.
    /// </summary>
    private static bool RequiresChopping(BaseListSyntax node, FormatContext context)
    {
        SyntaxToken opener =
            context.IsLeading(node)
                ? default
                : node.ColonToken;

        return node.Types.Count > 2
            || (
                node.Types.Count > 1
                && context.IsSyntaxWidthExceeded(node.ColonToken, node.GetLastToken(), 50)
            )
            || context.StaysSeparated(node.ColonToken, node.Types[0])
            || context.IsAuthoredMultiline(
                opener,
                node.Types.GetWithSeparators(),
                default,
                includeWidth: false
            );
    }

    private static bool ExceedsWidth(BaseListSyntax node, FormatContext context) =>
        node.Types.Count >= 2
        && context.IsMaxLineLengthExceeded(node.ColonToken);

    private static void Normalize(BaseListSyntax node, FormatContext context, uint indent, bool expanded)
    {
        SyntaxNodeOrToken previous = node.ColonToken;

        foreach (SyntaxNodeOrToken part in node.Types.GetWithSeparators())
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            _ = context.ReformatBoundary(
                previous,
                part,
                BoundaryLayout.Structural(
                    indent,
                    expanded
                    && part.IsNode
                    && previous != node.ColonToken
                )
            );

            previous = part;
        }
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        BaseListSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    )
    {
        if (context.GetAttachedChildBaseline(parent, child) is { } attached)
        {
            return attached;
        }

        if (parent.Parent is BaseTypeDeclarationSyntax)
        {
            return context.IsLineLeading(child)
                ? (parent, 1u)
                : (
                    ChildBaselines.GetPrecedingDirectComponent(parent, child),
                    0u
                );
        }

        return context.GetDefaultChildBaseline(parent, child);
    }
}
