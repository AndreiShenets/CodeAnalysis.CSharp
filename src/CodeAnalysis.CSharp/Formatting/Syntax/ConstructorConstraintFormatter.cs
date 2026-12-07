using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of constructor constraint syntax.</summary>
/// <example>With default options:
/// <code><![CDATA[
/// // Before:
/// class C<T> where T : new
///
///     (
///     ) { }
/// // After:
/// class C<T> where T : new() { }
/// // Before:
/// class C<T>
///     where T
///         : class,
///             new(
///
///         // reserved
///     )
/// { }
/// // After:
/// class C<T>
///     where T
///         : class,
///             new(
///                 // reserved
///             )
/// { }
/// // Before and after (unchanged):
/// class C<T> where T : new ( ) { }
/// ]]></code></example>
internal sealed class ConstructorConstraintFormatter
    : SyntaxFormatter<ConstructorConstraintSyntax>
{
    internal static ConstructorConstraintFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ConstructorConstraintSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.NewKeyword) => InlineSeparator.None,
                    _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void Join(ConstructorConstraintSyntax node, FormatContext context)
    {
        _ = context.JoinWhitespaceOnly(node.NewKeyword, node.OpenParenToken, InlineSeparator.None);
        _ = context.JoinWhitespaceOnly(node.OpenParenToken, node.CloseParenToken, InlineSeparator.None);
    }

    protected override void ReformatLayout(ConstructorConstraintSyntax node, FormatContext context)
    {
        uint openIndentCount = context.GetBaseline(node.OpenParenToken);
        uint closeIndentCount = context.GetBaseline(node.CloseParenToken);
        uint commentIndentCount = closeIndentCount + 1;

        _ = context.PlaceHeaderBoundary(
            node.NewKeyword,
            node.OpenParenToken,
            openIndentCount
        );

        _ = context.PlaceHeaderBoundary(
            node.OpenParenToken,
            node.CloseParenToken,
            closeIndentCount,
            commentIndentCount
        );
    }

    protected override bool WillBeMultiline(
        ConstructorConstraintSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.StaysSeparated(node.NewKeyword, node.OpenParenToken)
        || context.StaysSeparated(node.OpenParenToken, node.CloseParenToken);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ConstructorConstraintSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() switch
        {
            SyntaxKind.OpenParenToken =>
                (
                    context.GetLineLeadingToken(parent.GetFirstToken()),
                    1u
                ),

            SyntaxKind.CloseParenToken =>
                (
                    context.GetLineLeadingToken(parent.OpenParenToken),
                    0u
                ),

            _ => context.GetDefaultChildBaseline(parent, child)
        };
}
