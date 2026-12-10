using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

/// <summary>
/// Reads <see cref="FormatContext.GetBaseline"/> for parts of parsed trees in their authored layout: one unformatted
/// context per tree root.
/// </summary>
internal sealed class StructuralBaselines(
    bool dotnetFormatCompatibility = FormattingOptions.DefaultDotnetFormatCompatibility
)
{
    private readonly Dictionary<SyntaxNode, FormatContext> _contexts = [];

    internal uint GetBaseline(SyntaxNodeOrToken part) => GetContext(part).GetBaseline(part);

    private FormatContext GetContext(SyntaxNodeOrToken part)
    {
        SyntaxNode root = part.SyntaxTree!.GetRoot();

        if (!_contexts.TryGetValue(root, out FormatContext? context))
        {
            GapTable gaps = new(root, CancellationToken.None);

            context =
                new(
                    gaps,
                    new FormattingOptions(120, IndentStyle.Space, 4, EndOfLine.Lf, dotnetFormatCompatibility),
                    SyntaxFactory.LineFeed,
                    TestSemanticModels.Create(root.SyntaxTree),
                    CancellationToken.None
                );

            _contexts[root] = context;
        }

        return context;
    }
}
