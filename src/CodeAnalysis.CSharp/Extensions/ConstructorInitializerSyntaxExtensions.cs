using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ConstructorInitializerSyntaxExtensions
{
    extension(ConstructorInitializerSyntax node)
    {
        /// <summary>
        /// Joins a whitespace-separated keyword/argument opener and normalizes the colon/keyword and
        /// keyword/opener boundaries at their structural baselines before ordinary child traversal.
        /// </summary>
        /// <remarks>
        /// Preserves constructor-owned exterior boundaries, inline spacing and argument-list interiors.
        /// Comments and directives protect separation; child baselines follow the initializer's structural placement.
        /// Argument-list formatting owns width expansion and interior reconciliation after attachment changes.
        /// </remarks>
        /// <example>With four-space indentation and parent placement established:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     C()
        ///         : base
        ///         ()
        ///     { }
        /// }
        /// // After:
        /// class C
        /// {
        ///     C()
        ///         : base()
        ///     { }
        /// }
        /// // Before and After (unchanged: the comment protects the placed opener):
        /// class C
        /// {
        ///     C()
        ///         : base // arguments
        ///         ()
        ///     { }
        /// }
        /// </code></example>
        internal (ConstructorInitializerSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint keywordIndentCount = indentationWalker.GetIndentCount(node.ThisOrBaseKeyword);
            uint openerIndentCount = indentationWalker.GetIndentCount(node.ArgumentList);

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                node.ThisOrBaseKeyword.JoinWhitespaceOnlyBoundary(node.ArgumentList, default, cancellationToken);

            ConstructorInitializerSyntax result =
                joined
                    ? node.WithThisOrBaseKeyword(node.ThisOrBaseKeyword.WithTrailingTrivia(trailing))
                        .WithArgumentList(node.ArgumentList.WithLeadingTrivia(leading))
                    : node;

            (result, bool keywordChanged) =
                result.ReformatBoundaries(
                    [result.ColonToken, result.ThisOrBaseKeyword],
                    BoundaryLayout.Structural(keywordIndentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool openerChanged) =
                result.ReformatBoundaries(
                    [result.ThisOrBaseKeyword, result.ArgumentList],
                    BoundaryLayout.Structural(openerIndentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, joined || keywordChanged || openerChanged);
        }
    }
}
