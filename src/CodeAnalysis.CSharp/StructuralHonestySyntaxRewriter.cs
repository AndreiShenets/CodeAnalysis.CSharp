using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp;

public sealed class StructuralHonestySyntaxRewriter : CSharpSyntaxRewriter
{
    // Temporary
#pragma warning disable IDE0052
    private readonly int _maxLineLength;
    private readonly string _singleIndentation;
    private readonly SyntaxTrivia _newLine;
    private readonly CancellationToken _cancellationToken;
#pragma warning restore IDE0052

    public bool DoAnalysisOnly { get; set; }
    public bool ChangesRequired { get; set; }

    public StructuralHonestySyntaxRewriter(
        SyntaxNode root,
        FormattingOptions formattingOptions,
        CancellationToken cancellationToken
    )
    {
        _maxLineLength = formattingOptions.MaxLineLength;
        _singleIndentation = formattingOptions.GetSingleIndentation();
        _newLine = formattingOptions.CreateEndOfLineTrivia(root, cancellationToken);
        _cancellationToken = cancellationToken;
    }

    public override SyntaxNode? Visit(SyntaxNode? node)
    {
        if (node is null)
        {
            return null;
        }

        // Analysis only needs to know whether at least one rewrite is required.
        // Once that is known we can stop traversing the rest of the tree.
        if (DoAnalysisOnly && ChangesRequired)
        {
            return node;
        }

        return base.Visit(node);
    }

    public override SyntaxToken VisitToken(SyntaxToken token)
    {
        // Keep the same short-circuit at token level so the analysis walk exits early everywhere.
        if (DoAnalysisOnly && ChangesRequired)
        {
            return token;
        }

        return token;
    }
}
