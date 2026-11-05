using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class EnumMemberDeclarationSyntaxExtensions
{
    /// <summary>
    /// Formats exterior attribute-sequence boundaries and the following identifier at the member baseline.
    /// The containing enum places the first member token and separators; attribute-list and value-clause
    /// interiors remain child-owned. Shared sequence formatting preserves inline layouts that fit.
    /// </summary>
    internal static (EnumMemberDeclarationSyntax Node, bool Changed) ReformatLayout(
        this EnumMemberDeclarationSyntax node,
        FormattingOptions options,
        uint indentCount,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    ) =>
        node.ReformatAttributeSequence(options, indentCount, newLine, cancellationToken);
}
