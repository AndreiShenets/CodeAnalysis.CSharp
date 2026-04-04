using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests;

public sealed class StructuralHonestyIndentationWalkerTests
{
    [Test]
    public async Task Compilation_unit_has_zero_indentation_depth()
    {
        SyntaxNode root = ParseRoot("class C { }");
        StructuralHonestyIndentationWalker walker = new(root);

        await Assert.That(walker.GetIndentationCount(root, CancellationToken.None)).IsEqualTo(0);
    }

    [Test]
    public async Task Wrapped_equals_value_clause_accumulates_member_and_value_depth()
    {
        SyntaxNode root = ParseRoot(
            """
            class C
            {
                private static readonly string Value =
                    GetValue(
                        1,
                        2
                    );

                private static string GetValue(int a, int b) => $"{a}:{b}";
            }
            """
        );

        FieldDeclarationSyntax field = root.DescendantNodes().OfType<FieldDeclarationSyntax>().Single();
        InvocationExpressionSyntax invocation = root.DescendantNodes().OfType<InvocationExpressionSyntax>().Single();
        ArgumentSyntax firstArgument = root.DescendantNodes().OfType<ArgumentSyntax>().First();
        StructuralHonestyIndentationWalker walker = new(root);

        await Assert.That(walker.GetIndentationCount(field, CancellationToken.None)).IsEqualTo(1);
        await Assert.That(walker.GetIndentationCount(invocation, CancellationToken.None)).IsEqualTo(2);
        await Assert.That(walker.GetIndentationCount(firstArgument, CancellationToken.None)).IsEqualTo(3);
    }

    [Test]
    public async Task Leading_equals_value_clause_uses_the_same_value_depth_as_wrapped_form()
    {
        SyntaxNode root = ParseRoot(
            """
            class C
            {
                private static readonly string Value
                    = GetValue(
                        1,
                        2
                    );

                private static string GetValue(int a, int b) => $"{a}:{b}";
            }
            """
        );

        InvocationExpressionSyntax invocation =
            root.DescendantNodes()
                .OfType<InvocationExpressionSyntax>()
                .First(static current => current.Expression.ToString() == "GetValue");
        ArgumentSyntax firstArgument = root.DescendantNodes().OfType<ArgumentSyntax>().First();
        StructuralHonestyIndentationWalker walker = new(root);

        await Assert.That(walker.GetIndentationCount(invocation, CancellationToken.None)).IsEqualTo(2);
        await Assert.That(walker.GetIndentationCount(firstArgument, CancellationToken.None)).IsEqualTo(3);
    }

    [Test]
    public async Task Await_expression_does_not_add_an_extra_indentation_level()
    {
        SyntaxNode root = ParseRoot(
            """
            using System.Threading.Tasks;

            class C
            {
                public async Task<string> GetAsync()
                {
                    return await GetValueAsync(
                        1,
                        2
                    );
                }

                private static Task<string> GetValueAsync(int a, int b) => Task.FromResult($"{a}:{b}");
            }
            """
        );

        AwaitExpressionSyntax awaitExpression = root.DescendantNodes().OfType<AwaitExpressionSyntax>().Single();
        InvocationExpressionSyntax invocation =
            root.DescendantNodes()
                .OfType<InvocationExpressionSyntax>()
                .First(static current => current.Expression.ToString() == "GetValueAsync");
        ArgumentSyntax firstArgument = root.DescendantNodes().OfType<ArgumentSyntax>().First();
        StructuralHonestyIndentationWalker walker = new(root);

        await Assert.That(walker.GetIndentationCount(awaitExpression, CancellationToken.None)).IsEqualTo(2);
        await Assert.That(walker.GetIndentationCount(invocation, CancellationToken.None)).IsEqualTo(2);
        await Assert.That(walker.GetIndentationCount(firstArgument, CancellationToken.None)).IsEqualTo(3);
    }

    [Test]
    public async Task Unsupported_enum_member_value_does_not_invent_extra_indentation()
    {
        SyntaxNode root = ParseRoot(
            """
            enum Values
            {
                FirstValue
                    = 1
                    + 2,
            }
            """
        );

        BinaryExpressionSyntax expression = root.DescendantNodes().OfType<BinaryExpressionSyntax>().Single();
        StructuralHonestyIndentationWalker walker = new(root);

        await Assert.That(walker.GetIndentationCount(expression, CancellationToken.None)).IsEqualTo(1);
    }

    [Test]
    public async Task Repeated_queries_reuse_cached_ancestor_results()
    {
        SyntaxNode root = ParseRoot(
            """
            class C
            {
                private static readonly string Value =
                    GetValue(
                        1,
                        2
                    );

                private static string GetValue(int a, int b) => $"{a}:{b}";
            }
            """
        );

        ArgumentSyntax argument = root.DescendantNodes().OfType<ArgumentSyntax>().Last();
        StructuralHonestyIndentationWalker walker = new(root);

        int firstResult = walker.GetIndentationCount(argument, CancellationToken.None);
        int cachedNodeCount = walker.CachedNodeCount;
        int secondResult = walker.GetIndentationCount(argument, CancellationToken.None);

        await Assert.That(secondResult).IsEqualTo(firstResult);
        await Assert.That(walker.CachedNodeCount).IsEqualTo(cachedNodeCount);
    }

    [Test]
    public async Task Querying_a_node_from_a_different_root_resets_the_cache()
    {
        SyntaxNode firstRoot = ParseRoot(
            """
            class C
            {
                private static readonly string Value =
                    GetValue(
                        1,
                        2
                    );

                private static string GetValue(int a, int b) => $"{a}:{b}";
            }
            """
        );
        SyntaxNode secondRoot = ParseRoot("class D { }");

        StructuralHonestyIndentationWalker walker = new(firstRoot);
        ArgumentSyntax firstArgument = firstRoot.DescendantNodes().OfType<ArgumentSyntax>().First();
        ClassDeclarationSyntax secondClass = secondRoot.DescendantNodes().OfType<ClassDeclarationSyntax>().Single();

        _ = walker.GetIndentationCount(firstArgument, CancellationToken.None);
        int firstCacheSize = walker.CachedNodeCount;

        _ = walker.GetIndentationCount(secondClass, CancellationToken.None);

        await Assert.That(ReferenceEquals(walker.ActiveRoot, secondRoot)).IsTrue();
        await Assert.That(walker.CachedNodeCount < firstCacheSize).IsTrue();
    }

    private static SyntaxNode ParseRoot(string source) => CSharpSyntaxTree.ParseText(source).GetRoot();
}
