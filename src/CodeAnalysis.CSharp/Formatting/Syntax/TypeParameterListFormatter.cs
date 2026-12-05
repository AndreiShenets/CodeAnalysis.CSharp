using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of type parameter list syntax.</summary>
/// <example>At max_line_length = 11 with default indentation after host placement:
/// <code>
/// // Before:
/// class
///     C&lt;T, U&gt;;
/// // After:
/// class
///     C&lt;
///         T,
///         U
///     &gt;;
/// // Before and after (unchanged: equality fits at max_line_length = 12):
/// class
///     C&lt;T, U&gt;;
/// </code></example>
internal sealed class TypeParameterListFormatter : SyntaxFormatter<TypeParameterListSyntax>
{
    internal static TypeParameterListFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(TypeParameterListSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.LessThanToken) => InlineSeparator.None,
                    _ when left.IsIn(node.Parameters) => InlineSeparator.None,
                    _ when left.IsSeparatorOf(node.Parameters) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void Join(TypeParameterListSyntax node, FormatContext context) =>
        context.JoinListCommas(node.Parameters);

    protected override void ReformatLayout(TypeParameterListSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);

        bool expanded =
            !context.StayedOnSameLine(node.LessThanToken, node.GreaterThanToken);

        _ = context.ReformatSeparatedList(
            node.LessThanToken,
            node.Parameters.GetWithSeparators(),
            node.GreaterThanToken,
            indentCount,
            expanded
        );

        if (!expanded && IsWidthExceededAfterExpectedParameterChopping(node, context, indentCount))
        {
            _ = context.ReformatSeparatedList(
                node.LessThanToken,
                node.Parameters.GetWithSeparators(),
                node.GreaterThanToken,
                indentCount,
                expanded: true
            );
        }
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        TypeParameterListSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() switch
        {
            SyntaxKind.GreaterThanToken => (parent, 0u),
            _ when child.IsNode || child.IsKind(SyntaxKind.CommaToken) => (parent, 1u),
            _ => context.GetDefaultChildBaseline(parent, child)
        };

    private static bool IsWidthExceededAfterExpectedParameterChopping(
        TypeParameterListSyntax node,
        FormatContext context,
        uint indentCount
    )
    {
        ParameterListSyntax? parameters =
            node.Parent switch
            {
                DelegateDeclarationSyntax declaration => declaration.ParameterList,
                TypeDeclarationSyntax declaration => declaration.ParameterList,
                MethodDeclarationSyntax declaration => declaration.ParameterList,
                LocalFunctionStatementSyntax declaration => declaration.ParameterList,
                _ => null
            };

        SyntaxToken opener = node.LessThanToken;
        SyntaxToken beforeName = context.PreviousToken(context.PreviousToken(opener));

        bool exceeded =
            parameters is { Parameters.Count: 0 } empty
            && context.IsMultiline(empty)
            && !context.OnSameLine(beforeName, opener)
                ? context.IsJoinedPrefixExceeded(opener, empty.CloseParenToken, indentCount)
                : context.IsMaxLineLengthExceeded(opener);

        return exceeded
            && (parameters is null || !context.FitsAfterParameterChopping(parameters, node.Parent!, opener, indentCount));
    }
}
