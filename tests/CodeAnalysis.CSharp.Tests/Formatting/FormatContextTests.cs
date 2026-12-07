using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Formatting;

public class FormatContextTests
{
    [Test]
    public async Task Width_prediction_is_recomputed_after_a_write_moves_the_line()
    {
        const string Source =
            """
            class C
            {
                void M()
                {
                    N(first, second);
                }
            }
            """;

        SyntaxTree tree = CSharpSyntaxTree.ParseText(Source);
        SyntaxNode root = tree.GetRoot();

        BlockSyntax body =
            root.DescendantNodes()
                .OfType<BlockSyntax>()
                .Single();

        ArgumentListSyntax arguments =
            root.DescendantNodes()
                .OfType<ArgumentListSyntax>()
                .Single();

        GapTable gaps = new(root, CancellationToken.None);

        FormatContext context =
            new(
                gaps,
                new FormattingOptions(30, IndentStyle.Space, 4, EndOfLine.Lf),
                SyntaxFactory.LineFeed,
                TestSemanticModels.Create(tree),
                CancellationToken.None
            );

        bool before = context.WillBeMultiline(arguments);

        bool moved =
            context.ReformatBoundary(
                body.OpenBraceToken,
                body.Statements[0],
                BoundaryLayout.Structural(6, breakRequired: true)
            );

        bool after = context.WillBeMultiline(arguments);

        await Assert.That(before).IsFalse();
        await Assert.That(moved).IsTrue();
        await Assert.That(after).IsTrue();
    }

    [Test]
    public async Task IsStaticPath_returns_true_for_Color_Color_parameter_accessing_static_member()
    {
        const string Source =
            """
            class Color
            {
                public static Color Red => new();
                public int Value => 1;
            }

            class C
            {
                void M(Color Color)
                {
                    _ = Color.Red;
                    _ = Color.Value;
                }
            }
            """;

        SyntaxTree tree = CSharpSyntaxTree.ParseText(Source);
        SyntaxNode root = tree.GetRoot();
        GapTable gaps = new(root, CancellationToken.None);

        FormatContext context =
            new(
                gaps,
                new FormattingOptions(120, IndentStyle.Space, 4, EndOfLine.Lf),
                SyntaxFactory.LineFeed,
                TestSemanticModels.Create(tree),
                CancellationToken.None
            );

        MemberAccessExpressionSyntax[] accesses =
            root.DescendantNodes()
                .OfType<MemberAccessExpressionSyntax>()
                .ToArray();

        await Assert
            .That(context.IsStaticPath(accesses[0].Expression))
            .IsTrue();

        await Assert
            .That(context.IsStaticPath(accesses[1].Expression))
            .IsFalse();
    }

    [Test]
    public async Task IsStaticPath_returns_true_for_using_alias_Color_Color_parameter()
    {
        const string Source =
            """
            using Alias = Color;

            class Color
            {
                public static Color Red => new();
            }

            class C
            {
                void M(Alias Color)
                {
                    _ = Color.Red;
                }
            }
            """;

        SyntaxTree tree = CSharpSyntaxTree.ParseText(Source);
        SyntaxNode root = tree.GetRoot();
        GapTable gaps = new(root, CancellationToken.None);

        FormatContext context =
            new(
                gaps,
                new FormattingOptions(120, IndentStyle.Space, 4, EndOfLine.Lf),
                SyntaxFactory.LineFeed,
                TestSemanticModels.Create(tree),
                CancellationToken.None
            );

        MemberAccessExpressionSyntax access =
            root.DescendantNodes()
                .OfType<MemberAccessExpressionSyntax>()
                .Single();

        await Assert.That(context.IsStaticPath(access.Expression)).IsTrue();
    }

    [Test]
    public async Task IsStaticPath_returns_false_for_explicitly_typed_local_variable()
    {
        const string Source =
            """
            class Sample
            {
                public string Name => "";
            }

            class C
            {
                void M()
                {
                    Sample value = new();
                    _ = value.Name;
                }
            }
            """;

        SyntaxTree tree = CSharpSyntaxTree.ParseText(Source);
        SyntaxNode root = tree.GetRoot();
        GapTable gaps = new(root, CancellationToken.None);

        FormatContext context =
            new(
                gaps,
                new FormattingOptions(120, IndentStyle.Space, 4, EndOfLine.Lf),
                SyntaxFactory.LineFeed,
                TestSemanticModels.Create(tree),
                CancellationToken.None
            );

        MemberAccessExpressionSyntax access =
            root.DescendantNodes()
                .OfType<MemberAccessExpressionSyntax>()
                .Single();

        await Assert.That(context.IsStaticPath(access.Expression)).IsFalse();
    }

    [Test]
    public async Task IsStaticPath_returns_true_when_simple_lambda_shadows_outer_parameter()
    {
        const string Source =
            """
            using System;

            class Color
            {
                public static class Nested
                {
                    public static int Read() => 1;
                }
            }

            class C
            {
                void M(string Color)
                {
                    Func<Color, int> f = Color => Color.Nested.Read();
                }
            }
            """;

        SyntaxTree tree = CSharpSyntaxTree.ParseText(Source);
        SyntaxNode root = tree.GetRoot();
        GapTable gaps = new(root, CancellationToken.None);

        FormatContext context =
            new(
                gaps,
                new FormattingOptions(120, IndentStyle.Space, 4, EndOfLine.Lf),
                SyntaxFactory.LineFeed,
                TestSemanticModels.Create(tree),
                CancellationToken.None
            );

        MemberAccessExpressionSyntax nestedAccess =
            root.DescendantNodes()
                .OfType<MemberAccessExpressionSyntax>()
                .First(
                    a =>
                        a.Name
                            .Identifier
                            .ValueText
                        == "Read"
                );

        await Assert
            .That(context.IsStaticPath(nestedAccess.Expression))
            .IsTrue();
    }

    [Test]
    public async Task IsStaticPath_returns_true_for_parameter_default_referencing_type_with_same_name()
    {
        const string Source =
            """
            class Color
            {
                public static class Nested
                {
                    public const int Read = 1;
                }
            }

            class C
            {
                void M(string Color, int n = Color.Nested.Read)
                {
                }
            }
            """;

        SyntaxTree tree = CSharpSyntaxTree.ParseText(Source);
        SyntaxNode root = tree.GetRoot();
        GapTable gaps = new(root, CancellationToken.None);

        FormatContext context =
            new(
                gaps,
                new FormattingOptions(120, IndentStyle.Space, 4, EndOfLine.Lf),
                SyntaxFactory.LineFeed,
                TestSemanticModels.Create(tree),
                CancellationToken.None
            );

        MemberAccessExpressionSyntax nestedAccess =
            root.DescendantNodes()
                .OfType<MemberAccessExpressionSyntax>()
                .First(
                    a =>
                        a.Name
                            .Identifier
                            .ValueText
                        == "Read"
                );

        await Assert
            .That(context.IsStaticPath(nestedAccess.Expression))
            .IsTrue();
    }

    [Test]
    public async Task IsStaticPath_returns_true_for_receiver_using_alias_and_global_using_alias()
    {
        const string GlobalSource = "global using GlobalAlias = Color;";

        const string Source =
            """
            using Color = Shade;

            class Shade
            {
                public static class Nested
                {
                    public static int Read() => 1;
                }
            }

            class C
            {
                void M(Shade Color, GlobalAlias GlobalParam)
                {
                    _ = Color.Nested.Read();
                    _ = GlobalParam.ToString();
                }
            }
            """;

        SyntaxTree globalTree = CSharpSyntaxTree.ParseText(GlobalSource);
        SyntaxTree tree = CSharpSyntaxTree.ParseText(Source);
        SyntaxNode root = tree.GetRoot();
        GapTable gaps = new(root, CancellationToken.None);

        CSharpCompilation compilation =
            CSharpCompilation.Create(
                "AliasTest",
                [globalTree, tree],
                TestSemanticModels.Create(tree)
                    .Compilation
                    .References,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
            );

        FormatContext context =
            new(
                gaps,
                new FormattingOptions(120, IndentStyle.Space, 4, EndOfLine.Lf),
                SyntaxFactory.LineFeed,
                compilation.GetSemanticModel(tree),
                CancellationToken.None
            );

        MemberAccessExpressionSyntax nestedAccess =
            root.DescendantNodes()
                .OfType<MemberAccessExpressionSyntax>()
                .First(
                    a =>
                        a.Name
                            .Identifier
                            .ValueText
                        == "Read"
                );

        await Assert
            .That(context.IsStaticPath(nestedAccess.Expression))
            .IsTrue();
    }
}
