using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class QualifiedNameSyntaxExtensions
{
    /// <summary>
    /// Normalizes only the left/dot/right boundaries at the supplied name's continuation level.
    /// Preserves authored breaks, inline spacing, spelling, child interiors and exterior trivia.
    /// The caller selects the eligible name scope; this operation never joins or expands for width.
    /// </summary>
    /// <example>
    /// With continuationIndentCount = 2 and default options, after the namespace has placed its name:
    /// <code>
    /// // Before:
    /// namespace
    ///     Example
    /// .// note
    /// Services;
    /// // After:
    /// namespace
    ///     Example
    ///         .// note
    ///         Services;
    /// </code>
    /// Inline Example.Services remains unchanged.
    /// </example>
    internal static (QualifiedNameSyntax Node, bool Changed) Reformat(
        this QualifiedNameSyntax node,
        FormattingOptions options,
        uint continuationIndentCount,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    ) =>
        node.ReformatBoundaries(
            [node.Left, node.DotToken, node.Right],
            BoundaryLayout.Structural(continuationIndentCount, breakRequired: false),
            options,
            newLine,
            cancellationToken
        );
}
