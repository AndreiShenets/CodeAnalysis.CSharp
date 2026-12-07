using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;

/// <summary>Queries shared by raw string literal and interpolated raw string formatters.</summary>
internal static class OperatorsQueries
{
    /// <summary>Aligns the closer at the opener's level, or one level in when the opener follows code.</summary>
    internal static string GetRawStringCloserIndentation(this FormatContext context, SyntaxNode node) =>
        context.Options
            .GetIndentation(
                context.GetBaseline(node)
                + (context.IsLeading(node) ? 0u : 1u)
            );
}
