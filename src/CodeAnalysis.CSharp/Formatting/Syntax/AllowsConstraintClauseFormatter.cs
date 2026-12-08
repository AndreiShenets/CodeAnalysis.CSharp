using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of allows constraint clause syntax.</summary>
/// <example>With default options:
/// <code><![CDATA[
/// // Before:
/// class C<T>
///     where T
///         : allows
///
///     ref struct
/// { }
/// // After:
/// class C<T>
///     where T
///         : allows
///             ref struct
/// { }
/// // Before:
/// class C<T>
///     where T
///         : allows ref
///             struct
/// { }
/// // After:
/// class C<T>
///     where T
///         : allows
///             ref
///             struct
/// { }
/// // Before and after (unchanged at default width):
/// class C<T> where T : allows  ref struct { }
/// ]]></code></example>
internal sealed class AllowsConstraintClauseFormatter : SyntaxFormatter<AllowsConstraintClauseSyntax>
{
    internal static AllowsConstraintClauseFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(AllowsConstraintClauseSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.AllowsKeyword) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(AllowsConstraintClauseSyntax node, FormatContext context)
    {
        if (node.Constraints.Count == 0)
        {
            return;
        }

        AllowsConstraintSyntax first = node.Constraints[0];
        uint indentCount = context.GetBaseline(first);

        _ = context.ReformatBoundary(
            node.AllowsKeyword,
            first,
            BoundaryLayout.Structural(
                indentCount,
                breakRequired: context.WillBeMultiline(first, includeWidth: false)
            )
        );

        if (context.OnSameLine(node.AllowsKeyword, first)
            && context.IsMaxLineLengthExceeded(first.GetFirstToken())
        )
        {
            _ = context.ReformatBoundary(
                node.AllowsKeyword,
                first,
                BoundaryLayout.Structural(indentCount, breakRequired: true)
            );
        }
    }

    protected override bool WillBeMultiline(
        AllowsConstraintClauseSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        node.Constraints.Count > 0
        && (
            !context.OnSameLine(node.AllowsKeyword, node.Constraints[0])
            || context.WillBeMultiline(node.Constraints[0], includeWidth: false)
        );

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        AllowsConstraintClauseSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.IsNode
        || child.IsKind(SyntaxKind.CommaToken)
            ? (
                context.GetLineLeadingToken(parent.GetFirstToken()),
                1u
            )
            : context.GetDefaultChildBaseline(parent, child);
}
