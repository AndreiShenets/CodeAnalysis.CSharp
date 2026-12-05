using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Places the catch declaration, filter and block.</summary>
/// <example>With clause level 2 and default options:
/// <code>
/// // Before:
///         catch
///             (System.Exception e) when (e.Data != null) { }
/// // After:
///         catch (System.Exception e) when (e.Data != null)
///         { }
/// // Before:
///         catch (System.Exception e) when (e.Message != null) { }
/// // After (Changed = true; the header is 51 columns):
///         catch (System.Exception e)
///             when (e.Message != null)
///         { }
/// </code>
/// </example>
internal sealed class CatchClauseFormatter : SyntaxFormatter<CatchClauseSyntax>
{
    internal static CatchClauseFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(CatchClauseSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.CatchKeyword) => InlineSeparator.Space,
                    _ when left.Is(node.Declaration) => InlineSeparator.Space,
                    _ => null
                }
        );

    private const uint InlineFilterHeaderLengthThreshold = 50;

    protected override void Join(CatchClauseSyntax node, FormatContext context)
    {
        if (node.Declaration is { } declaration)
        {
            _ = context.JoinWhitespaceOnly(node.CatchKeyword, declaration.OpenParenToken, InlineSeparator.Space);
        }
    }

    protected override void ReformatLayout(CatchClauseSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        if (node.Declaration is { } declaration)
        {
            _ = context.ReformatBoundary(
                node.CatchKeyword,
                declaration,
                BoundaryLayout.Structural(indent + 1, breakRequired: false)
            );
        }

        SyntaxNodeOrToken preceding = (SyntaxNodeOrToken?)node.Declaration ?? node.CatchKeyword;
        SyntaxNodeOrToken headerEnd = (SyntaxNodeOrToken?)node.Filter ?? preceding;

        _ = context.ReformatBoundary(
            headerEnd,
            node.Block,
            BoundaryLayout.Structural(indent, breakRequired: true)
        );

        if (node.Filter is not { } filter)
        {
            return;
        }

        SyntaxToken last = filter.GetLastToken();

        bool multilineHeader =
            context.WillBeMultiline(filter)
            || (
                node.Declaration is { } current
                && (
                    context.WillBeMultiline(current)
                    || !context.OnSameLine(node.CatchKeyword, current.OpenParenToken)
                )
            );

        bool separate =
            multilineHeader
            || (
                context.OnSameLine(preceding, filter)
                && (
                    context.OnSameLine(node.CatchKeyword, last)
                        ? context.IsSyntaxWidthExceeded(node.CatchKeyword, last, InlineFilterHeaderLengthThreshold)
                        : context.IsJoinedSyntaxWidthExceeded(node.CatchKeyword, last, InlineFilterHeaderLengthThreshold)
                )
            );

        _ = context.ReformatBoundary(
            preceding,
            filter,
            BoundaryLayout.Structural(indent + 1, breakRequired: separate)
        );

        if (context.OnSameLine(preceding, filter)
            && (
                context.IsMaxLineLengthExceeded(node.CatchKeyword)
                || (
                    !context.OnSameLine(node.CatchKeyword, last)
                    && context.IsJoinedMaxLineLengthExceeded(node.CatchKeyword, last)
                )
            ))
        {
            _ = context.ReformatBoundary(
                preceding,
                filter,
                BoundaryLayout.Structural(indent + 1, breakRequired: true)
            );
        }
    }
}
