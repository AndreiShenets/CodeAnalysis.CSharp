using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of property pattern clause syntax.</summary>
/// <example>At baseline 3 with four-space indentation:
/// <code>
/// // Before:
///             { Name: "A"
///
///             , Age: &gt; 18 }
/// // After:
///             {
///                 Name: "A",
///                 Age: &gt; 18
///             }
/// // Before and after (unchanged):
///             { Age: &gt; 18 }
/// </code></example>
internal sealed class PropertyPatternClauseFormatter : SyntaxFormatter<PropertyPatternClauseSyntax>
{
    internal static PropertyPatternClauseFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(PropertyPatternClauseSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
                    _ when left.IsSeparatorOf(node.Subpatterns) => InlineSeparator.Space,
                    _ when right.IsSeparatorOf(node.Subpatterns) => InlineSeparator.None,
                    _ when right.Is(node.CloseBraceToken) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(PropertyPatternClauseSyntax node, FormatContext context) =>
        context.JoinListCommas(node.Subpatterns);

    protected override void ReformatLayout(PropertyPatternClauseSyntax node, FormatContext context)
    {
        uint indentCount = GetLayoutBaseline(node, context);

        bool expanded =
            WillBeMultiline(node, context, includeWidth: true);

        _ = context.ReformatSeparatedList(
            node.OpenBraceToken,
            node.Subpatterns.GetWithSeparators(),
            node.CloseBraceToken,
            indentCount,
            expanded && node.Subpatterns.Count > 0
        );
    }

    protected override bool WillBeMultiline(
        PropertyPatternClauseSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        context.IsAuthoredMultiline(
            node.OpenBraceToken,
            node.Subpatterns.GetWithSeparators(),
            node.CloseBraceToken,
            includeWidth
        )
        || (
            node.Subpatterns.Count > 0
            && (
                ExceedsCompactWidth(node, context)
                || node.Subpatterns.Any(entry => context.WillBeMultiline(entry, includeWidth))
                || (
                    includeWidth
                    && (
                        context.IsMaxLineLengthExceeded(node.OpenBraceToken)
                        || WasSeparatedByParentForWidth(node, context)
                    )
                )
            )
        );

    internal static bool IsBarePropertyPattern(PatternSyntax pattern) =>
        pattern is RecursivePatternSyntax {
            Type: null,
            PositionalPatternClause: null,
            PropertyPatternClause: not null
        };

    internal static bool StartsWithBarePropertyPattern(PatternSyntax pattern)
    {
        while (pattern is BinaryPatternSyntax binary)
        {
            pattern = binary.Left;
        }

        return IsBarePropertyPattern(pattern);
    }

    internal static bool StartsWithMultilinePropertyPattern(
        PatternSyntax pattern,
        FormatContext context,
        bool includeWidth = true
    )
    {
        if (!context.Options.DotnetFormatCompatibility)
        {
            return false;
        }

        while (pattern is BinaryPatternSyntax binary)
        {
            pattern = binary.Left;
        }

        return
            pattern is RecursivePatternSyntax {
                Type: null,
                PositionalPatternClause: null,
                PropertyPatternClause: { } property
            }
            && context.WillBeMultiline(property, includeWidth);
    }

    internal static (SyntaxNodeOrToken Source, uint Offset) GetBinaryPropertyPatternBaseline(
        SyntaxNode node
    )
    {
        BinaryPatternSyntax? outerBinary = null;
        SyntaxNode? current = node;

        while (current is not null)
        {
            if (current is BinaryPatternSyntax binary)
            {
                outerBinary = binary;
            }
            else if (outerBinary is not null)
            {
                break;
            }

            current = current.Parent;
        }

        if (outerBinary is null)
        {
            return (node, 0u);
        }

        if (!StartsWithBarePropertyPattern(outerBinary))
        {
            return (outerBinary, 0u);
        }

        current = outerBinary.Parent;

        while (current is not null)
        {
            if (current is ListPatternSyntax or PositionalPatternClauseSyntax)
            {
                return (current, 1u);
            }

            if (current
                is ParenthesizedPatternSyntax
                or SubpatternSyntax
                or SwitchExpressionArmSyntax
                or CasePatternSwitchLabelSyntax
                or StatementSyntax
                or MemberDeclarationSyntax
            )
            {
                return (current, 0u);
            }

            current = current.Parent;
        }

        return (outerBinary, 0u);
    }

    private static bool IsBareOperandOfBinaryPattern(PropertyPatternClauseSyntax node) =>
        node.Parent is RecursivePatternSyntax {
            Type: null,
            PositionalPatternClause: null,
            Parent: BinaryPatternSyntax
        };

    private static uint GetLayoutBaseline(PropertyPatternClauseSyntax node, FormatContext context)
    {
        if (!context.Options.DotnetFormatCompatibility
            || !IsBareOperandOfBinaryPattern(node)
        )
        {
            return context.GetBaseline(node);
        }

        (SyntaxNodeOrToken source, uint offset) = GetBinaryPropertyPatternBaseline(node);

        return context.GetBaseline(source) + offset;
    }

    private static bool WasSeparatedByParentForWidth(PropertyPatternClauseSyntax node, FormatContext context)
    {
        if (!context.Options.DotnetFormatCompatibility
            || node.Parent is not RecursivePatternSyntax recursive
            || !context.IsLineLeading(node.OpenBraceToken)
        )
        {
            return false;
        }

        SyntaxNodeOrToken preceding =
            RecursivePatternFormatter.GetPartBefore(recursive, node) is { } beforeProperty
                ? beforeProperty
                : GetPrecedingBoundaryToken(recursive);

        return preceding != default
            && !context.StaysSeparated(preceding, node.OpenBraceToken);
    }

    private static SyntaxNodeOrToken GetPrecedingBoundaryToken(RecursivePatternSyntax recursive)
    {
        SyntaxNode current = recursive;

        while (current.Parent is BinaryPatternSyntax binary)
        {
            if (binary.Right == current)
            {
                return binary.OperatorToken;
            }

            current = binary;
        }

        return current.Parent switch
        {
            IsPatternExpressionSyntax isPattern => isPattern.IsKeyword,
            UnaryPatternSyntax unary => unary.OperatorToken,
            SubpatternSyntax { ExpressionColon: { } colon } => colon.ColonToken,
            _ => default
        };
    }

    private static bool ExceedsCompactWidth(PropertyPatternClauseSyntax node, FormatContext context) =>
        node.Parent is RecursivePatternSyntax recursive
            ? context.IsSyntaxWidthExceeded(
                recursive.GetFirstToken(),
                recursive.GetLastToken(),
                CompactTextLimit
            )
            : context.IsSyntaxWidthExceeded(node.OpenBraceToken, node.CloseBraceToken, CompactTextLimit);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        PropertyPatternClauseSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    )
    {
        if (context.Options.DotnetFormatCompatibility
            && IsBareOperandOfBinaryPattern(parent)
        )
        {
            (SyntaxNodeOrToken source, uint offset) = GetBinaryPropertyPatternBaseline(parent);

            return child == parent.CloseBraceToken
                ? (source, offset)
                : (source, offset + (context.IsLineLeading(child) ? 1u : 0u));
        }

        return child == parent.CloseBraceToken
            ? (parent, 0u)
            : context.GetDefaultChildBaseline(parent, child);
    }

    private const uint CompactTextLimit = 50;
}
