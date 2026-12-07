using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats a labeled statement's own boundaries at statement baseline <c>S</c>, whose label the host places at.</summary>
/// <example>At statement baseline 2 with default options:
/// <code>
/// // Before:
///     done: M(n);
/// // After:
///     done:
///         M(n);
/// // Before:
///     a: b: M(n);
/// // After:
///     a:
///     b:
///         M(n);
/// </code></example>
internal sealed class LabeledStatementFormatter
    : SyntaxFormatter<LabeledStatementSyntax>
{
    internal static LabeledStatementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(LabeledStatementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.IsIn(node.AttributeLists) => InlineSeparator.Space,
                    _ when left.Is(node.Identifier) => InlineSeparator.None,

                    _
                        when
                            left.Is(node.ColonToken)
                            && right.AsNode() is EmptyStatementSyntax
                        => InlineSeparator.None,

                    _ when left.Is(node.ColonToken) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(LabeledStatementSyntax node, FormatContext context) =>
        _ = context.JoinWhitespaceOnly(node.Identifier, node.ColonToken, InlineSeparator.None);

    protected override void ReformatLayout(LabeledStatementSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        uint labelIndent = StatementLayout.ToLabelIndent(indent);

        _ = context.ReformatUnaryOperandBoundary(node.Identifier, node.ColonToken, labelIndent);

        _ = context.ReformatBoundary(
            node.ColonToken,
            node.Statement,
            BoundaryLayout.Structural(
                node.Statement is LabeledStatementSyntax
                    ? labelIndent
                    : indent,
                breakRequired: true
            )
        );
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        LabeledStatementSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        (parent, 0);
}
