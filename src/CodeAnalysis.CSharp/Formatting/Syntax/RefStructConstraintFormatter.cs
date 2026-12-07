using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of ref struct constraint syntax.</summary>
/// <example>With default options:
/// <code><![CDATA[
/// // Before:
/// class C<T>
///     where T
///         : allows
///             ref
///
///             struct
/// { }
/// // After:
/// class C<T>
///     where T
///         : allows
///             ref
///             struct
/// { }
/// // Before (max_line_length = 21):
/// class C<T>
///     where T
///         : allows
///             ref struct
/// { }
/// // After:
/// class C<T>
///     where T
///         : allows
///             ref
///             struct
/// { }
/// // Before and after (unchanged at default width):
/// class C<T> where T : allows ref  struct { }
/// ]]></code></example>
internal sealed class RefStructConstraintFormatter
    : SyntaxFormatter<RefStructConstraintSyntax>
{
    internal static RefStructConstraintFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(RefStructConstraintSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.RefKeyword) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(RefStructConstraintSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node.StructKeyword);

        _ = context.ReformatBoundary(
            node.RefKeyword,
            node.StructKeyword,
            BoundaryLayout.Structural(indentCount, breakRequired: false)
        );

        if (context.OnSameLine(node.RefKeyword, node.StructKeyword)
            && context.IsMaxLineLengthExceeded(node.StructKeyword)
        )
        {
            _ = context.ReformatBoundary(
                node.RefKeyword,
                node.StructKeyword,
                BoundaryLayout.Structural(indentCount, breakRequired: true)
            );
        }
    }

    protected override bool WillBeMultiline(RefStructConstraintSyntax node, FormatContext context, bool includeWidth) =>
        !context.OnSameLine(node.RefKeyword, node.StructKeyword);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        RefStructConstraintSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child == parent.StructKeyword
            ? (parent, 0u)
            : context.GetDefaultChildBaseline(parent, child);
}
