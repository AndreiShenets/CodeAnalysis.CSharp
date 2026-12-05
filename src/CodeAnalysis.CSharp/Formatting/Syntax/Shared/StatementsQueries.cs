using System.Collections.Generic;
using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;

/// <summary>Shares the foreach header layout between the named and deconstructing forms.</summary>
internal static class StatementsQueries
{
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
            || variableParts.Any(part => part.AsNode() is { } variable && context.WillBeMultiline(variable));

        if (node.AwaitKeyword.IsKind(SyntaxKind.AwaitKeyword))
        {
            _ = context.JoinWhitespaceOnly(node.AwaitKeyword, node.ForEachKeyword, InlineSeparator.Space);
            keywordIndent += context.OnSameLine(node.AwaitKeyword, node.ForEachKeyword) ? 0u : 1u;

            _ = context.ReformatBoundary(
                node.AwaitKeyword,
                node.ForEachKeyword,
                BoundaryLayout.Structural(keywordIndent, breakRequired: false)
            );
        }

        _ = context.JoinWhitespaceOnly(node.ForEachKeyword, node.OpenParenToken, InlineSeparator.Space);

        bool openerInline = context.OnSameLine(node.ForEachKeyword, node.OpenParenToken);
        uint parenIndent = keywordIndent + (openerInline ? 0u : 1u);
        uint bodyIndent = node.Statement is BlockSyntax ? indent : indent + 1;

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

        SyntaxToken last = context.PreviousToken(node.CloseParenToken);

        bool expanded =
            context.HasBreakBetweenDirectParts(node, node.OpenParenToken, last)
            || !context.OnSameLine(last, node.CloseParenToken)
            || multilinePart;

        ReformatHeader(expanded);

        if (!expanded
            && openerInline
            && !(leading && context.FollowsNarrowLeftPart(context.NextToken(node.OpenParenToken)))
            && context.IsMaxLineLengthExceeded(node.OpenParenToken))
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
                    required: false,
                    join: InlineSeparator.Space
                );
            }

            Place(variableParts[variableParts.Count - 1], node.InKeyword, parenIndent + 1, expanded);
            Place(node.InKeyword, node.Expression, parenIndent + 1, required: false, join: InlineSeparator.Space);

            Place(
                node.Expression,
                node.CloseParenToken,
                parenIndent,
                required: expanded,
                join: expanded ? null : InlineSeparator.None
            );
        }

        void Place(
            SyntaxNodeOrToken previous,
            SyntaxNodeOrToken part,
            uint partIndent,
            bool required,
            InlineSeparator? join = null
        )
        {
            if (join is not { } separator || !context.JoinWhitespaceOnly(previous, part, separator))
            {
                _ = context.ReformatBoundary(previous, part, BoundaryLayout.Structural(partIndent, required));
            }
        }
    }
}
