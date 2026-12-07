using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Formatting;

public class FormatterRegistryTests
{
    [Test]
    public async Task Every_node_kind_has_a_formatter_or_is_explicitly_unsupported()
    {
        SyntaxKind[] nodeKinds = GetNodeKinds();

        SyntaxKind[] missingFormatters =
            nodeKinds
                .Except(UnsupportedKinds.All)
                .Where(static kind => FormatterRegistry.Get(kind) is null)
                .ToArray();

        SyntaxKind[] registeredExclusions =
            UnsupportedKinds.All
                .Where(static kind => FormatterRegistry.Get(kind) is not null)
                .ToArray();

        SyntaxKind[] unknownExclusions =
            UnsupportedKinds.All
                .Except(nodeKinds)
                .ToArray();

        await Assert.That(missingFormatters).IsEmpty();
        await Assert.That(registeredExclusions).IsEmpty();
        await Assert.That(unknownExclusions).IsEmpty();
    }

    [Test]
    public async Task Each_formatter_owns_the_syntax_class_of_its_kinds()
    {
        Dictionary<SyntaxKind, Type> nodeTypes = CollectFixtureNodeTypes();
        List<string> mismatches = [];

        foreach (SyntaxKind kind in GetNodeKinds().Except(UnsupportedKinds.All))
        {
            Type? formatterNodeType = GetFormatterNodeType(FormatterRegistry.Get(kind));

            if (!nodeTypes.TryGetValue(kind, out Type? nodeType))
            {
                mismatches.Add($"{kind}: no fixture contains this kind");
            }
            else if (formatterNodeType != nodeType)
            {
                mismatches.Add(
                    $"{kind}: {formatterNodeType?.Name ?? "no formatter"} registered, {nodeType.Name} parsed"
                );
            }
        }

        await Assert.That(mismatches).IsEmpty();
    }

    /// <summary>
    /// Returns every kind Roslyn parses as a node: kinds that are neither tokens nor trivia, plus structured trivia
    /// (documentation comments and directives).
    /// </summary>
    private static SyntaxKind[] GetNodeKinds() =>
        Enum.GetValues<SyntaxKind>()
            .Distinct()
            .Where(
                static kind =>
                    kind is not (SyntaxKind.None or SyntaxKind.List)
                    && !SyntaxFacts.IsAnyToken(kind)
                    && (
                        !SyntaxFacts.IsTrivia(kind)
                        || SyntaxFacts.IsDocumentationCommentTrivia(kind)
                        || SyntaxFacts.IsPreprocessorDirective(kind)
                    )
            )
            .ToArray();

    /// <summary>Returns the <c>TNode</c> of the formatter's <see cref="SyntaxFormatter{TNode}"/> base.</summary>
    private static Type? GetFormatterNodeType(ISyntaxFormatter? formatter)
    {
        for (Type? type = formatter?.GetType(); type is not null; type = type.BaseType)
        {
            if (type.IsGenericType
                && type.GetGenericTypeDefinition()
                    == typeof(SyntaxFormatter<>)
            )
            {
                return type.GetGenericArguments()[0];
            }
        }

        return null;
    }

    /// <summary>
    /// Parses every string literal in the syntax test sources as C# and maps each node kind to its syntax class.
    /// </summary>
    private static Dictionary<SyntaxKind, Type> CollectFixtureNodeTypes()
    {
        string syntaxTests = Path.Combine(FindTestProjectDirectory(), "Syntax");
        CSharpParseOptions options = new(LanguageVersion.Preview);
        Dictionary<SyntaxKind, Type> nodeTypes = [];

        // Kinds no formatting fixture contains.
        AddNodeTypes(
            nodeTypes,
            CSharpSyntaxTree
                .ParseText(
                    """
                    class C
                    {
                        void M(__arglist) => M(__arglist(1));

                        List<int> l = [with(capacity: 1), 1];
                    }
                    """,
                    options
                )
                .GetRoot()
        );

        foreach (string file in Directory.EnumerateFiles(syntaxTests, "*.cs", SearchOption.AllDirectories))
        {
            SyntaxNode testRoot = CSharpSyntaxTree.ParseText(File.ReadAllText(file), options).GetRoot();

            foreach (LiteralExpressionSyntax literal in testRoot.DescendantNodes().OfType<LiteralExpressionSyntax>())
            {
                if (!literal.IsKind(SyntaxKind.StringLiteralExpression)
                    || literal.Token
                        .ValueText
                        .Length
                        < 8
                )
                {
                    continue;
                }

                SyntaxNode fixture =
                    CSharpSyntaxTree
                        .ParseText(
                            literal.Token
                                .ValueText
                                .Replace("$$", string.Empty),
                            options
                        )
                        .GetRoot();

                AddNodeTypes(nodeTypes, fixture);
            }
        }

        return nodeTypes;
    }

    // Deterministic CI builds map CallerFilePath to /_/, so locate the sources from the test output directory.
    private static string FindTestProjectDirectory()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);

        while (
            directory is not null
            && !File.Exists(Path.Combine(directory.FullName, "CodeAnalysis.CSharp.Tests.csproj"))
        )
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new DirectoryNotFoundException("Test project directory not found.");
    }

    private static void AddNodeTypes(Dictionary<SyntaxKind, Type> nodeTypes, SyntaxNode root)
    {
        foreach (SyntaxNode node in root.DescendantNodesAndSelf(descendIntoTrivia: true))
        {
            nodeTypes.TryAdd(node.Kind(), node.GetType());
        }
    }
}
