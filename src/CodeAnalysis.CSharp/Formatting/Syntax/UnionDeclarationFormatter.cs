using System.Collections.Generic;
using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

#if ROSLYN_5_12_OR_GREATER
/// <summary>Formats the declaration header and body.</summary>
/// <example><code><![CDATA[
/// // Before:
/// [System.Obsolete] [System.Serializable]  public  union  U <T> (T, int)  where T : class  {  }
/// // After:
/// [System.Obsolete][System.Serializable] public union U<T>(T, int) where T : class { }
/// ]]></code></example>
internal sealed class UnionDeclarationFormatter : SyntaxFormatter<UnionDeclarationSyntax>
{
    internal static UnionDeclarationFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(UnionDeclarationSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    private static InlineSeparator? InlineSeparatorFor(UnionDeclarationSyntax node, SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
        (left, right) switch
        {
            // Before the base list and constraint arms, which would space the gap after them.
            _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
            _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when left.Is(node.Keyword) => InlineSeparator.Space,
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

    protected override void Join(UnionDeclarationSyntax node, FormatContext context) =>
        TypeDeclarationLayout.Join(node, context);

    protected override void ReformatLayout(UnionDeclarationSyntax node, FormatContext context) =>
        TypeDeclarationLayout.Reformat(node, context);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        UnionDeclarationSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        TypeDeclarationLayout.GetChildBaseline(parent, child, context);
}
#endif
