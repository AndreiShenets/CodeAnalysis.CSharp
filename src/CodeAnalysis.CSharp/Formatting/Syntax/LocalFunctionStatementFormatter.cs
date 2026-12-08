using System.Collections.Generic;
using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats local-function-owned header, attribute, constraint-start, body-start and terminator boundaries.</summary>
/// <example>At statement level 2, with max_line_length = 18 and default indentation:
/// <code>
/// // Before:
/// class C
/// {
///     void M()
///     {
///         static void LocalWithAVeryLongName() { }
///     }
/// }
/// // After:
/// class C
/// {
///     void M()
///     {
///         static
///             void
///             LocalWithAVeryLongName()
///         { }
///     }
/// }
/// </code></example>
internal sealed class LocalFunctionStatementFormatter : SyntaxFormatter<LocalFunctionStatementSyntax>
{
    internal static LocalFunctionStatementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(LocalFunctionStatementSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    // Before the base list and constraint arms, which would space the gap after them.
                    _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
                    _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                    _ when left.Is(node.ReturnType) => InlineSeparator.Space,
                    _ when left.Is(node.Identifier) => InlineSeparator.None,
                    _ when left.Is(node.ExpressionBody) => InlineSeparator.None,
                    _ when left.Is(node.TypeParameterList) => InlineSeparator.None,
                    _ when left.IsIn(node.ConstraintClauses) => InlineSeparator.Space,
                    _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
                    _ when right.Is(node.ExpressionBody) => InlineSeparator.Space,
                    _ when right.Is(node.ReturnType) => InlineSeparator.Space,
                    _ when right.Is(node.Body) => InlineSeparator.Space,
                    _ when right.IsIn(node.ConstraintClauses) => InlineSeparator.Space,
                    _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void Join(LocalFunctionStatementSyntax node, FormatContext context)
    {
        _ = context.JoinListOpener(node.Identifier, node.TypeParameterList);

        _ = context.JoinListOpener(
            node.TypeParameterList?.GreaterThanToken
            ?? node.Identifier,
            node.ParameterList
        );
    }

    protected override void ReformatLayout(LocalFunctionStatementSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        bool multilineType = context.WillBeMultiline(node.ReturnType, includeWidth: false);
        uint parameterIndent = context.GetBaseline(node.ParameterList);
        SyntaxToken firstHeader = context.GetFirstHeaderToken(node);

        ReformatStructure(node, context, indent, multilineType, parameterIndent);

        if (context.ReformatConstraintSectionForWidth(node, node.ConstraintClauses, SectionIndent()))
        {
            ReformatStructure(node, context, indent, multilineType, parameterIndent);
        }

        if (context.FitsAfterParameterChopping(node.ParameterList, node, firstHeader, indent))
        {
            return;
        }

        if (
            (
                node.Body is not null
                || node.ExpressionBody is not null
            )
            && CanWrap(node.Identifier)
        )
        {
            if (
                context.ReformatBoundary(
                    node.ReturnType,
                    node.Identifier,
                    BoundaryLayout.Structural(indent + 1, breakRequired: true)
                )
            )
            {
                parameterIndent = indent + 1;
            }

            ReformatStructure(node, context, indent, multilineType, parameterIndent);
        }

        if (node.Modifiers.Count > 0
            && CanWrap(node.ReturnType.GetFirstToken())
        )
        {
            _ = context.ReformatBoundary(
                node.Modifiers.Last(),
                node.ReturnType,
                BoundaryLayout.Structural(indent + 1, breakRequired: true)
            );

            ReformatStructure(node, context, indent, multilineType, parameterIndent);
        }

        bool typeSeparated =
            node.Modifiers.Count > 0
            && !context.OnSameLine(
                node.Modifiers.Last(),
                node.ReturnType.GetFirstToken()
            );

        for (int index = node.Modifiers.Count - 1; typeSeparated && index > 0; index--)
        {
            if (!CanWrap(node.Modifiers[index]))
            {
                continue;
            }

            _ = context.ReformatBoundary(
                node.Modifiers[index - 1],
                node.Modifiers[index],
                BoundaryLayout.Structural(indent + 1, breakRequired: true)
            );

            ReformatStructure(node, context, indent, multilineType, parameterIndent);
        }

        uint SectionIndent() =>
            indent
            + (
                context.OnSameLine(firstHeader, node.Identifier)
                    ? 1u
                    : 2u
            );

        bool CanWrap(SyntaxToken part)
        {
            if (!context.OnSameLine(context.PreviousToken(part), part)
                || !context.IsMaxLineLengthExceeded(part, node)
                || context.FollowsNarrowLeftPart(part)
            )
            {
                return false;
            }

            uint lineIndent = indent + (context.OnSameLine(firstHeader, part) ? 0u : 1u);

            return context.IsMaxLineLengthExceeded(part, node, lineIndent);
        }
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        LocalFunctionStatementSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    )
    {
        if (context.GetAttachedChildBaseline(parent, child) is { } attached)
        {
            return attached;
        }

        bool lineLeading = context.IsLineLeading(child);

        if (child.IsKind(SyntaxKind.ArrowExpressionClause))
        {
            if (!lineLeading)
            {
                return (
                    ChildBaselines.GetPrecedingDirectComponent(parent, child),
                    0
                );
            }

            if (context.HasMultilineSignature(parent))
            {
                return (parent.ParameterList, 1);
            }

            return context.GetDefaultChildBaseline(parent, child);
        }

        bool sameLine =
            context.OnSameLine(
                context.GetFirstHeaderToken(parent),
                context.FirstToken(child)
            );

        return (parent, sameLine ? 0u : 1u);
    }

    protected override (SyntaxNode Left, SyntaxNode Right)? GetWidthPriorityPair(
        LocalFunctionStatementSyntax node,
        FormatContext context
    ) =>
        node.TypeParameterList is { } typeParameters
            ? (typeParameters, node.ParameterList)
            : null;

    private static void ReformatStructure(
        LocalFunctionStatementSyntax node,
        FormatContext context,
        uint indent,
        bool multilineType,
        uint parameterIndent
    )
    {
        ReformatHeader(node, context, indent, multilineType);

        SyntaxNode headerEnd =
            (SyntaxNode?)node.ConstraintClauses.LastOrDefault()
            ?? node.ParameterList;

        if (node.Body is null)
        {
            _ = context.ReformatBoundary(
                (SyntaxNode?)node.ExpressionBody ?? headerEnd,
                node.SemicolonToken,
                BoundaryLayout.Structural(indent, breakRequired: false)
            );
        }

        ReformatAttributes(node, context, indent);

        if (node.Body is { } body)
        {
            bool separate =
                HasMultilineHeaderOrBody(node, context)
                || context.IsMaxLineLengthExceeded(body.GetFirstToken(), node);

            _ = context.ReformatBoundary(
                headerEnd,
                body,
                BoundaryLayout.Structural(indent, breakRequired: separate)
            );
        }
        else if (node.ExpressionBody is { } expressionBody)
        {
            bool multilineSignature = context.HasMultilineSignature(node);

            bool separate =
                node.ConstraintClauses.Any(
                    clause =>
                        !context.OnSameLine(
                            context.PreviousToken(clause.WhereKeyword),
                            clause.WhereKeyword
                        )
                )
                || (
                    !context.WillBeMultiline(expressionBody, includeWidth: false)
                    && (
                        multilineSignature
                        || context.IsMaxLineLengthExceeded(expressionBody.ArrowToken, node)
                    )
                );

            uint arrowIndent = (multilineSignature ? parameterIndent : indent) + 1;

            _ = context.ReformatBoundary(
                headerEnd,
                expressionBody,
                BoundaryLayout.Structural(arrowIndent, breakRequired: separate)
            );

            if (!multilineSignature
                && node.ParameterList.Parameters.Count > 0
                && context.WillBeMultiline(node.ParameterList)
            )
            {
                _ = context.ReformatBoundary(
                    headerEnd,
                    expressionBody,
                    BoundaryLayout.Structural(
                        parameterIndent + 1,
                        breakRequired: !context.WillBeMultiline(expressionBody, includeWidth: false)
                    )
                );
            }
        }

        ReformatAttributes(node, context, indent);
    }

    private static void ReformatHeader(
        LocalFunctionStatementSyntax node,
        FormatContext context,
        uint indent,
        bool multilineType
    )
    {
        SyntaxToken first = context.GetFirstHeaderToken(node);

        if (node.AttributeLists.Count > 0
            && context.IsLeading(first)
        )
        {
            _ = context.ReformatLeadingTrivia(first, indent);
        }

        List<SyntaxNodeOrToken> parts = [];

        foreach (SyntaxToken modifier in node.Modifiers)
        {
            parts.Add(modifier);
        }

        parts.Add(node.ReturnType);
        parts.Add(node.Identifier);

        if (node.TypeParameterList is { } typeParameters)
        {
            parts.Add(typeParameters);
        }

        parts.Add(node.ParameterList);

        _ = context.ReformatBoundaries(
            parts,
            BoundaryLayout.Structural(indent + 1, breakRequired: false)
        );

        if (node.ReturnType is not RefTypeSyntax
            && multilineType
        )
        {
            BoundaryLayout continuation = BoundaryLayout.Structural(indent + 1, breakRequired: true);

            if (node.Modifiers.Count > 0)
            {
                _ = context.ReformatBoundary(
                    node.Modifiers.Last(),
                    node.ReturnType,
                    continuation
                );
            }

            _ = context.ReformatBoundary(node.ReturnType, node.Identifier, continuation);
        }

        uint constraintIndent =
            indent
            + (
                context.OnSameLine(first, node.Identifier)
                    ? 1u
                    : 2u
            );

        _ = context.ReformatConstraintSection(node.ConstraintClauses, first, node.ParameterList, constraintIndent);
    }

    private static bool HasMultilineHeaderOrBody(LocalFunctionStatementSyntax node, FormatContext context) =>
        context.SpansLines(
            context.GetFirstHeaderToken(node),
            node.GetLastToken()
        );

    private static void ReformatAttributes(LocalFunctionStatementSyntax node, FormatContext context, uint indent)
    {
        if (node.AttributeLists.Count > 0)
        {
            _ = context.ReformatAttributeSequence(
                node,
                indent,
                HasMultilineHeaderOrBody(node, context)
            );
        }
    }
}
