using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of a <see cref="VariableDeclarationSyntax"/>.</summary>
/// <example>With a field host at baseline 1:
/// <code>
/// // Input: public static int LongMemberName = 1; (max_line_length = 38)
/// // Result: true; "    public static int LongMemberName =" fits.
/// // Input: public static int LongMemberName; (max_line_length = 38)
/// // Result: false; there is no initializer reduction.
/// // Input: public static int First = 1, Second = 2; (max_line_length = 32)
/// // Result: true; "    public static int First = 1," fits.
/// </code></example>
internal sealed class VariableDeclarationFormatter : SyntaxFormatter<VariableDeclarationSyntax>
{
    internal static VariableDeclarationFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(VariableDeclarationSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    protected override void ReformatLayout(VariableDeclarationSyntax node, FormatContext context)
    {
        if (node.Variables.Count == 0)
        {
            return;
        }

        uint indent = context.GetBaseline(node);
        bool typeJoins = context.WillJoinToOneLine(node.Type);
        SyntaxNodeOrToken previous = node.Type;

        foreach (SyntaxNodeOrToken part in node.Variables.GetWithSeparators())
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            if (!part.IsToken || !context.JoinWhitespaceOnly(previous, part, InlineSeparator.None))
            {
                bool breakRequired = part.IsNode && part != node.Variables[0];

                _ = context.ReformatBoundary(previous, part, BoundaryLayout.Structural(indent + 1, breakRequired));
            }

            previous = part;
        }

        VariableDeclaratorSyntax first = node.Variables[0];
        SyntaxToken typeStart = node.Type.GetFirstToken();

        if (context.IsLeading(node) && CanMoveDeclaratorsForWidth(node, context, indent, typeJoins))
        {
            SyntaxToken joinedThrough = first.GetFirstToken();

            if (first.Initializer is { } initializer && AccessAndCreationQueries.CanJoinLoneEquals(context, initializer))
            {
                joinedThrough = initializer.EqualsToken;
            }

            bool exceeded =
                typeJoins || joinedThrough != first.GetFirstToken()
                    ? context.IsJoinedMaxLineLengthExceeded(typeStart, joinedThrough)
                    : context.IsMaxLineLengthExceeded(typeStart);

            if (exceeded)
            {
                _ = context.ReformatBoundary(node.Type, first, BoundaryLayout.Structural(indent + 1, breakRequired: true));
            }
        }
    }

    protected override bool WillBeMultiline(VariableDeclarationSyntax node, FormatContext context, bool includeWidth) =>
        node.Variables.Count > 1 || context.IsMultilineByDefault(node, includeWidth);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        VariableDeclarationSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.IsKind(SyntaxKind.VariableDeclarator)
        && !context.IsLineLeading(child)
        && parent.Parent is { } host
        && host is not (ForStatementSyntax or UsingStatementSyntax or FixedStatementSyntax)
        && parent.GetFirstToken() != FormatContext.GetFirstHeaderToken(host)
        && context.IsLineLeading(parent)
            ? (parent, 1u)
            : context.GetDefaultChildBaseline(parent, child);

    internal static bool FitsAfterDeclaratorSplits(
        VariableDeclarationSyntax node,
        FormatContext context,
        SyntaxNode bound,
        uint indent
    )
    {
        if (node.Variables.Count > 1)
        {
            SyntaxToken comma = node.Variables.GetSeparator(0);

            if (context.OnSameLine(context.PreviousToken(comma), comma)
                && !context.IsMaxLineLengthExceeded(comma, bound, indent, comma)
            )
            {
                return true;
            }
        }

        return node.Variables.Count > 0
            && node.Variables[0].Initializer is { } initializer
            && context.FitsAfterValueSplit(initializer, bound, node.GetFirstToken(), indent);
    }

    private static bool CanMoveDeclaratorsForWidth(
        VariableDeclarationSyntax node,
        FormatContext context,
        uint indent,
        bool typeJoins
    )
    {
        TypeSyntax type = node.Type;
        VariableDeclaratorSyntax first = node.Variables[0];
        uint indentSize = context.Options.IndentSize;

        if (!context.OnSameLine(type, first)
            || (!typeJoins && context.IsMultiline(type))
            || !(typeJoins
                ? context.IsJoinedSyntaxWidthExceeded(type.GetFirstToken(), type.GetLastToken(), indentSize)
                : context.IsSyntaxWidthExceeded(type.GetFirstToken(), type.GetLastToken(), indentSize))
        )
        {
            return false;
        }

        if (first.Initializer is not { } initializer)
        {
            return true;
        }

        if (!typeJoins)
        {
            return !context.FitsAfterValueSplit(initializer, node, node.GetFirstToken());
        }

        long indentWidth = (long)indent * indentSize;

        return !context.OnSameLine(initializer.EqualsToken, initializer.Value)
            || indentWidth >= context.Options.MaxLineLength
            || context.IsJoinedSyntaxWidthExceeded(
                node.GetFirstToken(),
                initializer.EqualsToken,
                (uint)(context.Options.MaxLineLength - indentWidth)
            );
    }

    private static InlineSeparator? InlineSeparatorFor(
        VariableDeclarationSyntax node,
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right
    ) =>
        (left, right) switch
        {
            _ when left.Is(node.Type) => InlineSeparator.Space,
            _ when left.IsIn(node.Variables) => InlineSeparator.None,
            _ when left.IsSeparatorOf(node.Variables) => InlineSeparator.Space,
            _ => null
        };
}
