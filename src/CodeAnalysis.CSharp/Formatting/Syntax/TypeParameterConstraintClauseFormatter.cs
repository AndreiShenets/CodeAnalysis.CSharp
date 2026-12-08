using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of type parameter constraint clause syntax.</summary>
/// <example>At baseline 1 and max_line_length = 25:
/// <code><![CDATA[
/// // Before:
/// class C<T>
///     where T : class, new()
/// { }
/// // After:
/// class C<T>
///     where T
///         : class,
///             new()
/// { }
/// // Before and after (unchanged at max_line_length = 26):
/// class C<T>
///     where T : class, new()
/// { }
/// ]]></code></example>
internal sealed class TypeParameterConstraintClauseFormatter
    : SyntaxFormatter<TypeParameterConstraintClauseSyntax>
{
    internal static TypeParameterConstraintClauseFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(TypeParameterConstraintClauseSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.WhereKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.Name) => InlineSeparator.Space,
                    _ when left.Is(node.ColonToken) => InlineSeparator.Space,
                    _ when left.IsIn(node.Constraints) => InlineSeparator.None,
                    _ when left.IsSeparatorOf(node.Constraints) => InlineSeparator.Space,
                    _ => null
                }
        );

    /// <summary>
    /// Joins the list commas and the first constraint to the colon; a break after a trailing colon moves before it.
    /// </summary>
    protected override void Join(TypeParameterConstraintClauseSyntax node, FormatContext context)
    {
        context.JoinListCommas(node.Constraints);

        if (node.Constraints.Count == 0)
        {
            return;
        }

        if (context.OnSameLine(node.Name, node.ColonToken))
        {
            context.MoveBreakBefore(
                node.ColonToken,
                node.Constraints[0].GetFirstToken(),
                InlineSeparator.Space
            );
        }
        else
        {
            _ = context.JoinWhitespaceOnly(node.ColonToken, node.Constraints[0], InlineSeparator.Space);
        }
    }

    protected override void ReformatLayout(TypeParameterConstraintClauseSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);

        ReformatCore(node, context, indentCount, expandForWidth: false);

        if (HasMultilineConstraintLayout(node, context))
        {
            return;
        }

        SyntaxToken last = node.GetLastToken();

        // A leading clause measures its whole line; an inline clause leaves the header's width to the declaration.
        bool exceedsLineWidth =
            context.IsLeading(node)
                ? context.IsMaxLineLengthExceeded(node.WhereKeyword)
                : context.IsMaxLineLengthExceeded(node.WhereKeyword, node);

        if (exceedsLineWidth
            || context.IsSyntaxWidthExceeded(node.WhereKeyword, last, CompactTextLimit)
        )
        {
            ReformatCore(node, context, indentCount, expandForWidth: true);
        }
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        TypeParameterConstraintClauseSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        context.GetAttachedChildBaseline(parent, child)
        ?? (
            child.IsKind(SyntaxKind.CommaToken)
            || child.AsNode() is TypeParameterConstraintSyntax
                ? (parent, 2u)
                : (parent, 1u)
        );

    private const uint CompactTextLimit = 50;

    private static void ReformatCore(
        TypeParameterConstraintClauseSyntax node,
        FormatContext context,
        uint indentCount,
        bool expandForWidth
    )
    {
        bool expanded =
            expandForWidth
            || HasMultilineConstraintLayout(node, context);

        uint prefixIndentCount = indentCount + 1;
        uint constraintIndentCount = prefixIndentCount + 1;

        _ = context.ReformatBoundary(
            node.WhereKeyword,
            node.Name,
            BoundaryLayout.Structural(prefixIndentCount, breakRequired: false)
        );

        _ = context.ReformatBoundary(
            node.Name,
            node.ColonToken,
            BoundaryLayout.Structural(prefixIndentCount, breakRequired: expanded)
        );

        SyntaxNodeOrToken previous = node.ColonToken;

        foreach (SyntaxNodeOrToken part in node.Constraints.GetWithSeparators())
        {
            _ = context.ReformatBoundary(
                previous,
                part,
                BoundaryLayout.Structural(
                    constraintIndentCount,
                    expanded
                    && part.IsNode
                    && previous != node.ColonToken
                )
            );

            previous = part;
        }
    }

    private static bool HasMultilineConstraintLayout(TypeParameterConstraintClauseSyntax node, FormatContext context)
    {
        SyntaxNodeOrToken previous = node.WhereKeyword;

        SyntaxNodeOrToken[] parts =
            [
                node.Name,
                node.ColonToken,
                .. node.Constraints.GetWithSeparators()
            ];

        foreach (SyntaxNodeOrToken part in parts)
        {
            if (
                !context.OnSameLine(
                    context.LastToken(previous),
                    context.FirstToken(part)
                )
                || (
                    part.AsNode() is TypeParameterConstraintSyntax constraint
                    && ConstraintStaysMultiline(constraint, context)
                )
            )
            {
                return true;
            }

            previous = part;
        }

        return false;
    }

    private static bool ConstraintStaysMultiline(TypeParameterConstraintSyntax constraint, FormatContext context) =>
        constraint switch
        {
            ClassOrStructConstraintSyntax
            or ConstructorConstraintSyntax
            or AllowsConstraintClauseSyntax
                => context.WillBeMultiline(constraint, includeWidth: false),

            TypeConstraintSyntax { Type: NameSyntax name } => NameStaysMultiline(name, context),
            _ => context.WillBeMultiline(constraint, includeWidth: false)
        };

    private static bool NameStaysMultiline(NameSyntax name, FormatContext context) =>
        name switch
        {
            GenericNameSyntax generic =>
                context.StaysSeparated(generic.Identifier, generic.TypeArgumentList)
                || context.WillBeMultiline(generic.TypeArgumentList, includeWidth: false),

            QualifiedNameSyntax qualified =>
                context.StaysSeparated(qualified.Left, qualified.DotToken)
                || context.StaysSeparated(qualified.DotToken, qualified.Right)
                || NameStaysMultiline(qualified.Left, context)
                || NameStaysMultiline(qualified.Right, context),

            _ => context.WillBeMultiline(name, includeWidth: false)
        };
}
