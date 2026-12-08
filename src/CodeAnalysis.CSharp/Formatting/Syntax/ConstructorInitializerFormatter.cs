using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Joins a whitespace-separated keyword/argument opener and normalizes the colon/keyword and
/// keyword/opener boundaries at their structural baselines before ordinary child traversal.
/// </summary>
/// <example>With four-space indentation and parent placement established:
/// <code>
/// // Before:
/// class C
/// {
///     C()
///         : base
///         ()
///     { }
/// }
/// // After:
/// class C
/// {
///     C()
///         : base()
///     { }
/// }
/// // Before and After (unchanged: the comment protects the placed opener):
/// class C
/// {
///     C()
///         : base // arguments
///         ()
///     { }
/// }
/// </code></example>
internal sealed class ConstructorInitializerFormatter : SyntaxFormatter<ConstructorInitializerSyntax>
{
    internal static ConstructorInitializerFormatter Instance { get; } = new();

    /// <summary>A leading colon joins its keyword; the keyword joins its argument list.</summary>
    protected override void Join(ConstructorInitializerSyntax node, FormatContext context)
    {
        if (context.IsLeading(node.ColonToken))
        {
            _ = context.JoinWhitespaceOnly(node.ColonToken, node.ThisOrBaseKeyword, InlineSeparator.Space);
        }

        _ = context.JoinWhitespaceOnly(node.ThisOrBaseKeyword, node.ArgumentList, InlineSeparator.None);
    }

    protected override void ReformatLayout(ConstructorInitializerSyntax node, FormatContext context)
    {
        uint keywordIndentCount = context.GetBaseline(node.ThisOrBaseKeyword);
        uint openerIndentCount = context.GetBaseline(node.ArgumentList);

        _ = context.ReformatBoundary(
            node.ColonToken,
            node.ThisOrBaseKeyword,
            BoundaryLayout.Structural(keywordIndentCount, breakRequired: false)
        );

        _ = context.ReformatBoundary(
            node.ThisOrBaseKeyword,
            node.ArgumentList,
            BoundaryLayout.Structural(openerIndentCount, breakRequired: false)
        );
    }

    protected override void NormalizeInlineSpacing(ConstructorInitializerSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) => InlineSeparatorFor(node, left, right)
        );

    private static InlineSeparator? InlineSeparatorFor(
        ConstructorInitializerSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.ColonToken) => InlineSeparator.Space,
            _ when left.Is(node.ThisOrBaseKeyword) => InlineSeparator.None,
            _ => null
        };

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ConstructorInitializerSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    )
    {
        if (context.GetAttachedChildBaseline(parent, child) is { } attached)
        {
            return attached;
        }

        return (
            parent,
            context.IsLineLeading(child)
            && !context.IsLeading(parent)
                ? 1u
                : 0u
        );
    }
}
