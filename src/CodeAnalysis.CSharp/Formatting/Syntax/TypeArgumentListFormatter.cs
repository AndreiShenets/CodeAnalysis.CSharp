using System.Collections.Generic;
using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of type argument list syntax.</summary>
/// <example>At field level 1 and max_line_length = 26:
/// <code><![CDATA[
/// // Before:
///     System.Tuple<int, long>
///         value;
///     System.Type type =
///         typeof(System.Tuple<
///             ,
///         >);
/// // After:
///     System.Tuple<
///         int,
///         long
///     >
///         value;
///     System.Type type =
///         typeof(System.Tuple<,>);
/// ]]></code></example>
internal sealed class TypeArgumentListFormatter : SyntaxFormatter<TypeArgumentListSyntax>
{
    internal static TypeArgumentListFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(TypeArgumentListSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _
                        when
                            left.IsSeparatorOf(node.Arguments)
                            && right.IsIn(node.Arguments)
                        => InlineSeparator.Space,

                    _ when left.Is(node.LessThanToken) => InlineSeparator.None,
                    _ when left.IsIn(node.Arguments) => InlineSeparator.None,
                    _ when right.Is(node.GreaterThanToken) => InlineSeparator.None,
                    _ when right.IsSeparatorOf(node.Arguments) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void Join(TypeArgumentListSyntax node, FormatContext context)
    {
        if (!IsOmittedOnly(node))
        {
            context.JoinListCommas(node.Arguments);

            return;
        }

        if (!HasWhitespaceOnlyInterior(node, context))
        {
            return;
        }

        List<SyntaxToken> tokens = GetOmittedTokens(node);

        for (int index = 1; index < tokens.Count; index++)
        {
            _ = context.JoinWhitespaceOnly(tokens[index - 1], tokens[index], InlineSeparator.None);
        }
    }

    protected override void ReformatLayout(TypeArgumentListSyntax node, FormatContext context)
    {
        uint indentCount = context.GetBaseline(node);

        if (IsOmittedOnly(node))
        {
            if (!context.OnSameLine(node.LessThanToken, node.GreaterThanToken))
            {
                List<SyntaxToken> tokens = GetOmittedTokens(node);

                for (int index = 1; index < tokens.Count; index++)
                {
                    uint indentation =
                        index == tokens.Count - 1
                            ? indentCount
                            : indentCount + 1;

                    _ = context.ReformatBoundary(
                        tokens[index - 1],
                        tokens[index],
                        BoundaryLayout.Attached(indentation, breakRequired: true)
                            .WithCommentIndent(indentCount + 1)
                    );
                }
            }

            return;
        }

        bool expanded =
            context.IsAuthoredMultiline(
                node.LessThanToken,
                node.Arguments.GetWithSeparators(),
                node.GreaterThanToken,
                includeWidth: true
            );

        _ = context.ReformatSeparatedList(
            node.LessThanToken,
            node.Arguments.GetWithSeparators(),
            node.GreaterThanToken,
            indentCount,
            expanded
        );

        if (!expanded && ExceedsWidth(node, context))
        {
            _ = context.ReformatSeparatedList(
                node.LessThanToken,
                node.Arguments.GetWithSeparators(),
                node.GreaterThanToken,
                indentCount,
                expanded: true
            );
        }
    }

    protected override bool WillBeMultiline(TypeArgumentListSyntax node, FormatContext context, bool includeWidth) =>
        IsOmittedOnly(node)
            ? !context.OnSameLine(node.LessThanToken, node.GreaterThanToken)
                && !HasWhitespaceOnlyInterior(node, context)
            :
                context.IsAuthoredMultiline(
                    node.LessThanToken,
                    node.Arguments.GetWithSeparators(),
                    node.GreaterThanToken,
                    includeWidth
                )
                || (includeWidth && ExceedsWidth(node, context));

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        TypeArgumentListSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() switch
        {
            SyntaxKind.GreaterThanToken => (parent, 0u),

            _
                when
                    child.IsNode
                    || child.IsKind(SyntaxKind.CommaToken)
                => (parent, 1u),

            _ => context.GetDefaultChildBaseline(parent, child)
        };

    private static bool HasWhitespaceOnlyInterior(TypeArgumentListSyntax node, FormatContext context)
    {
        List<SyntaxToken> tokens = GetOmittedTokens(node);

        for (int index = 1; index < tokens.Count; index++)
        {
            if (!context.IsWhitespaceOnlyGap(tokens[index - 1], tokens[index]))
            {
                return false;
            }
        }

        return true;
    }

    private static List<SyntaxToken> GetOmittedTokens(TypeArgumentListSyntax node) =>
        [
            node.LessThanToken,
            .. node.Arguments.GetSeparators(),
            node.GreaterThanToken
        ];

    private static bool IsOmittedOnly(TypeArgumentListSyntax node) =>
        node.Arguments.All(static entry => entry is OmittedTypeArgumentSyntax);

    private static bool ExceedsWidth(TypeArgumentListSyntax node, FormatContext context)
    {
        if (node.Arguments.Count == 0)
        {
            return false;
        }

        SyntaxToken first = node.LessThanToken;

        if (GetFollowingArgumentList(node) is { } arguments
            && context.OnSameLine(first, arguments.OpenParenToken)
            && context.WillBeMultiline(arguments)
        )
        {
            return context.IsMaxLineLengthExceeded(first, context.Root, arguments.OpenParenToken);
        }

        if (DeclarationLayout.GetFollowingExpressionBody(node.Parent!) is { } expressionBody
            && context.OnSameLine(first, expressionBody.ArrowToken)
            && !context.IsMaxLineLengthExceeded(first, context.Root, expressionBody.ArrowToken)
        )
        {
            return false;
        }

        if (DeclarationLayout.GetFollowingParameterList(node.Parent!) is { Parameters.Count: > 0 } parameters
            && context.OnSameLine(first, parameters.GetFirstToken())
        )
        {
            return context.IsMaxLineLengthExceeded(first, context.Root, parameters.GetFirstToken());
        }

        if (DeclarationLayout.GetFollowingInitializer(node.Parent!) is { } initializer
            && context.FitsAfterValueSplit(initializer, context.Root, first)
        )
        {
            return false;
        }

        return context.IsMaxLineLengthExceeded(first);
    }

    private static ArgumentListSyntax? GetFollowingArgumentList(TypeArgumentListSyntax node)
    {
        SyntaxNode? name = node.Parent;

        while (
            name?.Parent is { } parent
            && parent switch
            {
                QualifiedNameSyntax qualified => qualified.Right == name,
                AliasQualifiedNameSyntax aliased => aliased.Name == name,
                MemberAccessExpressionSyntax access => access.Name == name,
                MemberBindingExpressionSyntax binding => binding.Name == name,
                _ => false
            }
        )
        {
            name = parent;
        }

        return name?.Parent switch
        {
            InvocationExpressionSyntax invocation
                when invocation.Expression == name
                => invocation.ArgumentList,

            ObjectCreationExpressionSyntax creation
                when creation.Type == name
                => creation.ArgumentList,

            PrimaryConstructorBaseTypeSyntax entry
                when entry.Type == name
                => entry.ArgumentList,

            _ => null
        };
    }
}
