using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of ref type syntax.</summary>
/// <example>
/// With four-space indentation and continuationIndentCount = 2, applying ref-type-owned boundaries only:
/// <code>
/// // Before:
/// class C
/// {
///     ref
///
/// readonly int M() { throw new System.Exception(); }
/// }
/// // After:
/// class C
/// {
///     ref
///         readonly int M() { throw new System.Exception(); }
/// }
/// // Before and After (Changed = false; inline comments do not require separation):
/// class C
/// {
///     ref /* reference */ readonly int M() { throw new System.Exception(); }
/// }
/// </code>
/// With max_line_length = 16, after the method moved its name and the whole ref type:
/// <code>
/// // Before:
///     public
///         ref readonly int
///         M();
/// // After:
///     public
///         ref
///         readonly
///         int
///         M();
/// </code>
/// </example>
internal sealed class RefTypeFormatter
    : SyntaxFormatter<RefTypeSyntax>
{
    internal static RefTypeFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(RefTypeSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.RefKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.ReadOnlyKeyword) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(RefTypeSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node.Type);
        bool typeMultiline = context.WillBeMultiline(node.Type);
        SyntaxToken typeStart = node.Type.GetFirstToken();

        SyntaxToken lastKeyword =
            node.ReadOnlyKeyword.RawKind == 0
                ? node.RefKeyword
                : node.ReadOnlyKeyword;

        if (node.ReadOnlyKeyword.RawKind != 0)
        {
            _ = context.ReformatBoundary(
                node.RefKeyword,
                node.ReadOnlyKeyword,
                BoundaryLayout.Structural(indentCount, breakRequired: false)
            );
        }

        _ = context.ReformatBoundary(
            lastKeyword,
            node.Type,
            BoundaryLayout.Structural(indentCount, breakRequired: typeMultiline)
        );

        bool startsHost = context.StartsHost(node);

        if (context.OnSameLine(lastKeyword, typeStart)
            && context.IsMaxLineLengthExceeded(typeStart)
            && !(
                startsHost
                && context.FollowsNarrowLeftPart(typeStart)
            )
            && !context.FitsAfterFollowingReduction(node, typeStart)
        )
        {
            _ = context.ReformatBoundary(
                lastKeyword,
                node.Type,
                BoundaryLayout.Structural(indentCount, breakRequired: true)
            );
        }

        SyntaxToken readonlyKeyword = node.ReadOnlyKeyword;

        if (readonlyKeyword.RawKind != 0
            && context.OnSameLine(node.RefKeyword, readonlyKeyword)
            && context.IsMaxLineLengthExceeded(readonlyKeyword)
            && !(
                startsHost
                && context.FollowsNarrowLeftPart(readonlyKeyword)
            )
            && !context.FitsAfterFollowingReduction(node, typeStart)
        )
        {
            _ = context.ReformatBoundary(
                node.RefKeyword,
                readonlyKeyword,
                BoundaryLayout.Structural(indentCount, breakRequired: true)
            );
        }
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        RefTypeSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        (parent, 1u);
}
