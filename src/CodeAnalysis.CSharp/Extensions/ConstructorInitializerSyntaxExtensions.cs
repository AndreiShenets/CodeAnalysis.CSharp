using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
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

            (ConstructorInitializerSyntax result, bool colonJoined) =
                node.JoinLeadingColon(indentationWalker.IsLeading(node.ColonToken), cancellationToken);

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                result.ThisOrBaseKeyword.JoinWhitespaceOnlyBoundary(result.ArgumentList, default, cancellationToken);

            if (joined)
            {
                result =
                    result.WithThisOrBaseKeyword(result.ThisOrBaseKeyword.WithTrailingTrivia(trailing))
                        .WithArgumentList(result.ArgumentList.WithLeadingTrivia(leading));
            }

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

            return (result, colonJoined || joined || keywordChanged || openerChanged);
        }

        /// <summary>
        /// Joins the keyword to a leading colon with one space when only whitespace separates them.
        /// A trailing colon keeps its separated keyword; non-whitespace trivia protects separation.
        /// </summary>
        /// <param name="leadingColon">Whether the colon starts its line in the current layout.</param>
        /// <example>With parent placement established:
        /// <code>
        /// // Before:
        ///     C()
        ///         :
        ///         this(0)
        ///     { }
        /// // After:
        ///     C()
        ///         : this(0)
        ///     { }
        /// // Before and After (unchanged: trailing colon):
        ///     C() :
        ///         this(0)
        ///     { }
        /// </code></example>
        private (ConstructorInitializerSyntax Node, bool Changed) JoinLeadingColon(
            bool leadingColon,
            CancellationToken cancellationToken
        )
        {
            if (!leadingColon)
            {
                return (node, false);
            }

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                node.ColonToken.JoinWhitespaceOnlyBoundary(
                    node.ThisOrBaseKeyword,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            if (!joined)
            {
                return (node, false);
            }

            ConstructorInitializerSyntax result =
                node.WithColonToken(node.ColonToken.WithTrailingTrivia(trailing))
                    .WithThisOrBaseKeyword(node.ThisOrBaseKeyword.WithLeadingTrivia(leading));

            return (result, true);
        }
    }

    extension(ConstructorInitializerSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this constructor initializer's own parts to the separators of Roslyn's default
        /// C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// :  base ()
        /// // After:
        /// : base()
        /// ]]></code></example>
        internal (ConstructorInitializerSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this constructor initializer's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.ColonToken) => InlineSeparator.Space,
                _ when left.Is(node.ThisOrBaseKeyword) => InlineSeparator.None,
                _ => null
            };
    }
}
