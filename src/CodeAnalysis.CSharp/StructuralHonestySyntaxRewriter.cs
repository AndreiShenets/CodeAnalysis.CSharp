using System.Threading;
using CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace CodeAnalysis.CSharp;

public sealed class StructuralHonestySyntaxRewriter : CSharpSyntaxRewriter
{
    private readonly SyntaxNode _root;
    private readonly FormattingOptions _formattingOptions;
    private readonly CancellationToken _cancellationToken;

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
