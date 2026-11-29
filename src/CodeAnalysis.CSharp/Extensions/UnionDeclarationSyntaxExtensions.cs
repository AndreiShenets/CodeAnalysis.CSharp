#if ROSLYN_5_12_OR_GREATER
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class UnionDeclarationSyntaxExtensions
{
    internal static (UnionDeclarationSyntax Node, bool Changed) ReformatLayout(
        this UnionDeclarationSyntax node,
        FormattingOptions options,
        StructuralHonestyIndentationWalker indentationWalker,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    ) =>
        node.ReformatSingleKeywordTypeLayout(options, indentationWalker, newLine, cancellationToken);

    extension(UnionDeclarationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this union declaration's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [System.Obsolete] [System.Serializable]  public  union  U <T> (T, int)  where T : class  {  }
        /// // After:
        /// [System.Obsolete][System.Serializable] public union U<T>(T, int) where T : class { }
        /// ]]></code></example>
        internal (UnionDeclarationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this union declaration's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                // Before the base list and constraint arms, which would space the gap after them.
                _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when left.Is(node.Keyword) => InlineSeparator.Space,
                _ when left.Is(node.TypeParameterList) => InlineSeparator.None,
                _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
                _ when left.Is(node.BaseList) => InlineSeparator.Space,
                _ when left.IsIn(node.Members) => InlineSeparator.Space,
                _ when left.Is(node.CloseBraceToken) => InlineSeparator.None,
                _ when right.Is(node.TypeParameterList) => InlineSeparator.None,
                _ when right.Is(node.BaseList) => InlineSeparator.Space,
                _ when right.Is(node.ParameterList) => InlineSeparator.None,
                _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
                _ when right.Is(node.Keyword) => InlineSeparator.Space,
                _ when right.IsIn(node.ConstraintClauses) => InlineSeparator.Space,
                _ when right.Is(node.OpenBraceToken) => InlineSeparator.Space,
                _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ => null
            };
    }
}
#endif
