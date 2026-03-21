using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Analyzers.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Analyzers;

public sealed class StructuralHonestySyntaxRewriter : CSharpSyntaxRewriter
{
#pragma warning disable IDE0052
    private readonly SyntaxNode _root;
    private readonly FormattingOptions _formattingOptions;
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
        _root = root;
        _formattingOptions = formattingOptions;
        _cancellationToken = cancellationToken;
    }
}
