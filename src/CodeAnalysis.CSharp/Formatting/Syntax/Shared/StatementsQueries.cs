using System.Collections.Generic;
using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;

/// <summary>Shares the foreach header layout between the named and deconstructing forms.</summary>
internal static class StatementsQueries
{
    /// <summary>
    /// Joins the whitespace-only foreach header breaks that never depend on layout: <c>await</c>/<c>foreach</c>,
    /// <c>foreach</c>/<c>(</c>, between variable parts, and <c>in</c>/expression.
    /// </summary>
    internal static void JoinForEach(
        CommonForEachStatementSyntax node,
        FormatContext context,
        IReadOnlyList<SyntaxNodeOrToken> variableParts
    )
    {
        if (node.AwaitKeyword.IsKind(SyntaxKind.AwaitKeyword))
        {
            _ = context.JoinWhitespaceOnly(node.AwaitKeyword, node.ForEachKeyword, InlineSeparator.Space);
        }

        _ = context.JoinWhitespaceOnly(node.ForEachKeyword, node.OpenParenToken, InlineSeparator.Space);

        for (int index = 1; index < variableParts.Count; index++)
        {
            _ = context.JoinWhitespaceOnly(variableParts[index - 1], variableParts[index], InlineSeparator.Space);
        }

        _ = context.JoinWhitespaceOnly(node.InKeyword, node.Expression, InlineSeparator.Space);
    }

    internal static void ReformatForEach(
        CommonForEachStatementSyntax node,
        FormatContext context,
        IReadOnlyList<SyntaxNodeOrToken> variableParts
    )
    {
        uint indent = context.GetBaseline(node);
        uint keywordIndent = indent;
        bool leading = context.IsLeading(node);

        bool multilinePart =
            context.WillBeMultiline(node.Expression)
            || variableParts.Any(
                part =>
                    part.AsNode() is { } variable
                    && context.WillBeMultiline(variable)
            );

        if (node.AwaitKeyword.IsKind(SyntaxKind.AwaitKeyword))
        {
            keywordIndent +=
                context.OnSameLine(node.AwaitKeyword, node.ForEachKeyword)
                    ? 0u
                    : 1u;

            _ = context.ReformatBoundary(
                node.AwaitKeyword,
                node.ForEachKeyword,
                BoundaryLayout.Structural(keywordIndent, breakRequired: false)
            );
        }

        bool openerInline = context.OnSameLine(node.ForEachKeyword, node.OpenParenToken);
        uint parenIndent = keywordIndent + (openerInline ? 0u : 1u);

        uint bodyIndent =
            node.Statement is BlockSyntax
                ? indent
                : indent + 1;

        _ = context.ReformatBoundary(
            node.ForEachKeyword,
            node.OpenParenToken,
            BoundaryLayout.Structural(parenIndent, breakRequired: false)
        );

        _ = context.ReformatBoundary(
            node.CloseParenToken,
            node.Statement,
            BoundaryLayout.Structural(bodyIndent, breakRequired: true)
        );

        List<SyntaxNodeOrToken> headerParts =
            [
                node.OpenParenToken,
                .. variableParts,
                node.InKeyword,
                node.Expression
            ];

        bool expanded =
            !context.OnSameLine(node.Expression, node.CloseParenToken)
            || multilinePart;

        for (int index = 1; index < headerParts.Count; index++)
        {
            expanded |=
                !context.OnSameLine(
                    context.LastToken(headerParts[index - 1]),
                    context.FirstToken(headerParts[index])
                );
        }

        ReformatHeader(expanded);

        if (!expanded
            && openerInline
            && !(
                leading
                && context.FollowsNarrowLeftPart(context.NextToken(node.OpenParenToken))
            )
            && context.IsMaxLineLengthExceeded(node.OpenParenToken)
        )
        {
            ReformatHeader(expanded: true);
        }

        void ReformatHeader(bool expanded)
        {
            Place(node.OpenParenToken, variableParts[0], parenIndent + 1, expanded);

            for (int index = 1; index < variableParts.Count; index++)
            {
                context.CancellationToken.ThrowIfCancellationRequested();

                Place(
                    variableParts[index - 1],
                    variableParts[index],
                    parenIndent + 2,
                    required: false
                );
            }

            Place(
                variableParts[variableParts.Count - 1],
                node.InKeyword,
                parenIndent + 1,
                expanded
            );

            Place(node.InKeyword, node.Expression, parenIndent + 1, required: false);

            Place(
                node.Expression,
                node.CloseParenToken,
                parenIndent,
                required: expanded
            );
        }

        void Place(
            SyntaxNodeOrToken previous,
            SyntaxNodeOrToken part,
            uint partIndent,
            bool required
        ) =>
            _ = context.ReformatBoundary(
                previous,
                part,
                BoundaryLayout.Structural(partIndent, required)
            );
    }
}
