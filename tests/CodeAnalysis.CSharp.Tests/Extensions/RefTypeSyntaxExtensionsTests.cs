using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public class RefTypeSyntaxExtensionsTests
{
    [Test]
    public async Task Reformat_preserves_generic_interior_and_parent_owned_exterior()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                  /* before */ delegate

                 ref
                readonly
                System.Collections.Generic.Dictionary<
                 string,
                        System.Collections.Generic.List<
                 int
                    >
                 >

                 D()
                  /* after */ ;
                }
                """
            );

        (RefTypeSyntax result, bool changed) =
            node.Reformat(new FormattingOptions(120, IndentStyle.Space, 4, null), 2, SyntaxFactory.LineFeed, CancellationToken.None);

        string expected =
            """
            class C
            {
              /* before */ delegate

             ref
                    readonly
                    System.Collections.Generic.Dictionary<
             string,
                    System.Collections.Generic.List<
             int
                >
             >

             D()
              /* after */ ;
            }
            """;

        await Assert.That(changed).IsTrue();
        await Assert.That(node.SyntaxTree.GetRoot().ReplaceNode(node, result).ToFullString()).IsEqualTo(expected);
        await Assert.That(result.Type.WithoutLeadingTrivia().ToFullString()).IsEqualTo(node.Type.WithoutLeadingTrivia().ToFullString());
        await StructuralHonestyAnalyzer.VerifyAsync(expected);

        (_, bool secondPassChanged) =
            result.Reformat(new FormattingOptions(120, IndentStyle.Space, 4, null), 2, SyntaxFactory.LineFeed, CancellationToken.None);

        await Assert.That(secondPassChanged).IsFalse();
    }

    [Test]
    public async Task Reformat_preserves_tuple_interior()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    delegate ref
                (
                 int first,
                         string /* tuple
                 interior */ second
                 ) D();
                }
                """
            );

        (RefTypeSyntax result, bool changed) =
            node.Reformat(new FormattingOptions(120, IndentStyle.Space, 4, null), 2, SyntaxFactory.LineFeed, CancellationToken.None);

        string expected =
            """
            class C
            {
                delegate ref
                    (
             int first,
                     string /* tuple
             interior */ second
             ) D();
            }
            """;

        await Assert.That(changed).IsTrue();
        await Assert.That(node.SyntaxTree.GetRoot().ReplaceNode(node, result).ToFullString()).IsEqualTo(expected);
        await Assert.That(result.Type.WithoutLeadingTrivia().ToFullString()).IsEqualTo(node.Type.WithoutLeadingTrivia().ToFullString());
        await StructuralHonestyAnalyzer.VerifyAsync(expected);
    }

    [Test]
    public async Task Reformat_preserves_qualified_name_interior()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    delegate ref readonly
                System
                 . /* qualification
                   interior */ Int32 D();
                }
                """
            );

        (RefTypeSyntax result, bool changed) =
            node.Reformat(new FormattingOptions(120, IndentStyle.Space, 4, null), 2, SyntaxFactory.LineFeed, CancellationToken.None);

        string expected =
            """
            class C
            {
                delegate ref readonly
                    System
             . /* qualification
               interior */ Int32 D();
            }
            """;

        await Assert.That(changed).IsTrue();
        await Assert.That(node.SyntaxTree.GetRoot().ReplaceNode(node, result).ToFullString()).IsEqualTo(expected);
        await Assert.That(result.Type.WithoutLeadingTrivia().ToFullString()).IsEqualTo(node.Type.WithoutLeadingTrivia().ToFullString());
        await StructuralHonestyAnalyzer.VerifyAsync(expected);
    }

    [Test]
    public async Task Reformat_preserves_array_interior()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    delegate ref
                int
                 [
                      , /* rank */
                 ]
                 [
                       ] D();
                }
                """
            );

        (RefTypeSyntax result, bool changed) =
            node.Reformat(new FormattingOptions(120, IndentStyle.Space, 4, null), 2, SyntaxFactory.LineFeed, CancellationToken.None);

        string expected =
            """
            class C
            {
                delegate ref
                    int
             [
                  , /* rank */
             ]
             [
                   ] D();
            }
            """;

        await Assert.That(changed).IsTrue();
        await Assert.That(node.SyntaxTree.GetRoot().ReplaceNode(node, result).ToFullString()).IsEqualTo(expected);
        await Assert.That(result.Type.WithoutLeadingTrivia().ToFullString()).IsEqualTo(node.Type.WithoutLeadingTrivia().ToFullString());
        await StructuralHonestyAnalyzer.VerifyAsync(expected);
    }

    [Test]
    public async Task Reformat_preserves_nullable_interior()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                class C
                {
                    delegate ref
                readonly
                int /* nullable
                 interior */
                  ? D();
                }
                """
            );

        (RefTypeSyntax result, bool changed) =
            node.Reformat(new FormattingOptions(120, IndentStyle.Space, 4, null), 2, SyntaxFactory.LineFeed, CancellationToken.None);

        string expected =
            """
            class C
            {
                delegate ref
                    readonly
                    int /* nullable
             interior */
              ? D();
            }
            """;

        await Assert.That(changed).IsTrue();
        await Assert.That(node.SyntaxTree.GetRoot().ReplaceNode(node, result).ToFullString()).IsEqualTo(expected);
        await Assert.That(result.Type.WithoutLeadingTrivia().ToFullString()).IsEqualTo(node.Type.WithoutLeadingTrivia().ToFullString());
        await StructuralHonestyAnalyzer.VerifyAsync(expected);
    }

    [Test]
    public async Task Reformat_does_not_break_before_multiline_generic_type()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                delegate ref readonly System.Collections.Generic.List<
                  int
                 > D();
                """
            );

        (RefTypeSyntax result, bool changed) =
            node.Reformat(new FormattingOptions(10, IndentStyle.Space, 4, null), 1, SyntaxFactory.LineFeed, CancellationToken.None);

        await Assert.That(changed).IsFalse();
        await Assert.That(result).IsSameReferenceAs(node);
        await StructuralHonestyAnalyzer.CreateTest().WithMaxLineLength(10).VerifyAsync(
            """
            delegate ref readonly System.Collections.Generic.List<
              int
             > D();
            """
        );
    }

    [Test]
    public async Task Reformat_does_not_break_before_multiline_tuple_type()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                delegate ref (
                  int first,
                 int second) D();
                """
            );

        (RefTypeSyntax result, bool changed) =
            node.Reformat(new FormattingOptions(120, IndentStyle.Space, 4, null), 1, SyntaxFactory.LineFeed, CancellationToken.None);

        await Assert.That(changed).IsFalse();
        await Assert.That(result).IsSameReferenceAs(node);
        await StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate ref (
              int first,
             int second) D();
            """
        );
    }

    [Test]
    public async Task Reformat_does_not_break_before_multiline_qualified_type()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                delegate ref readonly System
                 . Int32 D();
                """
            );

        (RefTypeSyntax result, bool changed) =
            node.Reformat(new FormattingOptions(120, IndentStyle.Space, 4, null), 1, SyntaxFactory.LineFeed, CancellationToken.None);

        await Assert.That(changed).IsFalse();
        await Assert.That(result).IsSameReferenceAs(node);
        await StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate ref readonly System
             . Int32 D();
            """
        );
    }

    [Test]
    public async Task Reformat_does_not_break_before_multiline_array_type()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                delegate ref int
                 [
                      ,
                 ] D();
                """
            );

        (RefTypeSyntax result, bool changed) =
            node.Reformat(new FormattingOptions(120, IndentStyle.Space, 4, null), 1, SyntaxFactory.LineFeed, CancellationToken.None);

        await Assert.That(changed).IsFalse();
        await Assert.That(result).IsSameReferenceAs(node);
        await StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate ref int
             [
                  ,
             ] D();
            """
        );
    }

    [Test]
    public async Task Reformat_does_not_break_before_multiline_nullable_type()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                """
                delegate ref readonly int
                  ? D();
                """
            );

        (RefTypeSyntax result, bool changed) =
            node.Reformat(new FormattingOptions(120, IndentStyle.Space, 4, null), 1, SyntaxFactory.LineFeed, CancellationToken.None);

        await Assert.That(changed).IsFalse();
        await Assert.That(result).IsSameReferenceAs(node);
        await StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate ref readonly int
              ? D();
            """
        );
    }

    [Test]
    public async Task Reformat_normalizes_only_owned_eols_not_delegated_or_exterior_eols()
    {
        RefTypeSyntax node =
            CSharpSyntaxTree.ParseFirst<RefTypeSyntax>(
                "class C\r\n{\r\n    delegate\r\n ref\r\nreadonly\r\nSystem.Collections.Generic.List<\r\n int\r\n >\r\n D();\r\n}"
            );

        (RefTypeSyntax result, bool changed) =
            node.Reformat(new FormattingOptions(120, IndentStyle.Space, 4, "\n"), 2, SyntaxFactory.LineFeed, CancellationToken.None);

        await Assert.That(changed).IsTrue();
        await Assert.That(node.SyntaxTree.GetRoot().ReplaceNode(node, result).ToFullString()).IsEqualTo(
            "class C\r\n{\r\n    delegate\r\n ref\n        readonly\n        System.Collections.Generic.List<\r\n int\r\n >\r\n D();\r\n}"
        );
    }
}
