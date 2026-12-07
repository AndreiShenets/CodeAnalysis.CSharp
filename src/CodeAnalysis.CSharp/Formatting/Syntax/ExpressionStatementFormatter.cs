using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Joins or places the expression statement terminator.</summary>
/// <example>At statement baseline 2 with default options:
/// <code>
/// // Before:
/// class C
/// {
///     void M()
///     {
///         System.Console.WriteLine()
///                 ;
///
///         System.Console.WriteLine() // keep
///                 /* terminator */ ;
///     }
/// }
/// // After:
/// class C
/// {
///     void M()
///     {
///         System.Console.WriteLine();
///
///         System.Console.WriteLine() // keep
///         /* terminator */
///         ;
///     }
/// }
/// </code>
/// An already-inline <c>System.Console.WriteLine()  ;</c> is unchanged, as is an already
/// separated guarded semicolon at the supplied baseline.
/// </example>
internal sealed class ExpressionStatementFormatter
    : SyntaxFormatter<ExpressionStatementSyntax>
{
    internal static ExpressionStatementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ExpressionStatementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.Expression) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void Join(ExpressionStatementSyntax node, FormatContext context)
    {
        if (!node.SemicolonToken.IsMissing)
        {
            _ = context.JoinWhitespaceOnly(node.Expression, node.SemicolonToken, InlineSeparator.None);
        }
    }

    protected override void ReformatLayout(ExpressionStatementSyntax node, FormatContext context)
    {
        if (node.SemicolonToken.IsMissing)
        {
            return;
        }

        uint indent = context.GetBaseline(node);

        _ = context.ReformatBoundary(
            node.Expression,
            node.SemicolonToken,
            BoundaryLayout.Structural(indent, breakRequired: false)
        );
    }

    protected override bool WillBeMultiline(ExpressionStatementSyntax node, FormatContext context, bool includeWidth) =>
        context.WillBeMultilineWithJoinedTerminator(node, node.SemicolonToken, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ExpressionStatementSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() is SyntaxKind.SemicolonToken
            ? (parent, 0u)
            : context.GetDefaultChildBaseline(parent, child);
}
