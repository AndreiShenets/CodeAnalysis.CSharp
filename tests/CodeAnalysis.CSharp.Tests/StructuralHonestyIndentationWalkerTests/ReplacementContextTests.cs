using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests;

public class ReplacementContextTests
{
    [Test]
    public async Task Node_replacements_preserve_placement_and_indentation_across_repeated_and_unchanged_registration()
    {
        NamespaceDeclarationSyntax declaration =
            CSharpSyntaxTree.ParseFirst<NamespaceDeclarationSyntax>(
                """
                namespace N { using Alias = System.String; struct S { } }
                """
            );

        UsingDirectiveSyntax original = declaration.Usings[0];
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        uint indentCount = walker.GetIndentCount(original);

        UsingDirectiveSyntax first =
            original.WithNamespaceOrType(SyntaxFactory.ParseTypeName("System.Int32"));

        UsingDirectiveSyntax second =
            first.WithNamespaceOrType(SyntaxFactory.ParseTypeName("System.Int64"));

        await Assert.That(walker.IsLeading(original)).IsFalse();
        await Assert.That(first.Parent).IsNull();
        await Assert.That(second.Parent).IsNull();

        walker.UpdateKey(original, first);

        await Assert.That(walker.IsLeading(first)).IsFalse();

        walker.UpdateKey(first, first);

        await Assert.That(walker.IsLeading(first)).IsFalse();

        walker.UpdateKey(first, second);

        await Assert.That(walker.GetIndentCount(second)).IsEqualTo(indentCount);
        await Assert.That(walker.IsLeading(second)).IsFalse();
        await Assert.That(second.Parent).IsNull();
        await Assert.That(declaration.ToFullString()).IsEqualTo(
            """
            namespace N { using Alias = System.String; struct S { } }
            """
        );
    }

    [Test]
    public async Task Token_replacements_preserve_both_line_placements_and_indentation()
    {
        NamespaceDeclarationSyntax declaration =
            CSharpSyntaxTree.ParseFirst<NamespaceDeclarationSyntax>(
                """
                namespace N
                {
                    using System;
                    using System.Text
                        ;
                }
                """
            );

        SyntaxToken inline = declaration.Usings[0].SemicolonToken;
        SyntaxToken leading = declaration.Usings[1].SemicolonToken;
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        uint inlineIndentCount = walker.GetIndentCount(inline);
        uint leadingIndentCount = walker.GetIndentCount(leading);

        SyntaxToken first =
            inline.WithTrailingTrivia(SyntaxFactory.Comment("/* first */"));

        SyntaxToken replacement =
            first.WithTrailingTrivia(SyntaxFactory.Comment("/* current */"));

        SyntaxToken leadingReplacement =
            leading.WithTrailingTrivia(SyntaxFactory.Comment("/* leading */"));

        await Assert.That(walker.IsLeading(inline)).IsFalse();
        await Assert.That(walker.IsLeading(leading)).IsTrue();

        walker.UpdateKey(inline, first);
        walker.UpdateKey(first, replacement);
        walker.UpdateKey(leading, leadingReplacement);

        await Assert.That(walker.IsLeading(replacement)).IsFalse();
        await Assert.That(walker.IsLeading(leadingReplacement)).IsTrue();
        await Assert.That(walker.GetIndentCount(replacement)).IsEqualTo(inlineIndentCount);
        await Assert.That(walker.GetIndentCount(leadingReplacement)).IsEqualTo(leadingIndentCount);
        await Assert.That(replacement.Parent).IsNull();
        await Assert.That(leadingReplacement.Parent).IsNull();
    }

    [Test]
    public async Task Parent_owned_movement_uses_current_child_placement_instead_of_previous_child_context()
    {
        NamespaceDeclarationSyntax declaration =
            CSharpSyntaxTree.ParseFirst<NamespaceDeclarationSyntax>(
                """
                namespace N { using Alias = System.String; struct S { } }
                """
            );

        UsingDirectiveSyntax original = declaration.Usings[0];
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        UsingDirectiveSyntax inlineReplacement =
            original.WithNamespaceOrType(SyntaxFactory.ParseTypeName("System.Int32"));

        walker.UpdateKey(original, inlineReplacement);

        NamespaceDeclarationSyntax movedParent =
            declaration.WithUsings(
                SyntaxFactory.SingletonList(
                    inlineReplacement.WithLeadingTrivia(
                        SyntaxFactory.EndOfLine("\n"),
                        SyntaxFactory.Whitespace("    ")
                    )
                )
            );

        walker.UpdateKey(declaration, movedParent);

        UsingDirectiveSyntax moved = movedParent.Usings[0];

        UsingDirectiveSyntax currentReplacement =
            moved.WithNamespaceOrType(SyntaxFactory.ParseTypeName("System.Int64"));

        walker.UpdateKey(moved, currentReplacement);

        await Assert.That(walker.IsLeading(currentReplacement)).IsTrue();
        await Assert.That(walker.IsLeading(inlineReplacement)).IsFalse();
        await Assert.That(currentReplacement.Parent).IsNull();
    }

    [Test]
    public async Task Child_width_after_registered_parent_join_includes_current_exterior_prefix()
    {
        PrimaryConstructorBaseTypeSyntax original =
            CSharpSyntaxTree.ParseFirst<PrimaryConstructorBaseTypeSyntax>(
                """
                class LongBase(int x, int y) { }

                class C(int value)
                    : LongBase
                        (value + value, value + value)
                { }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        FormattingOptions options = new(40, IndentStyle.Space, 4, EndOfLine.Infer);

        await Assert.That(
            walker.IsMaxLineLengthExceeded(original.ArgumentList, original.ArgumentList, options)
        ).IsFalse();

        PrimaryConstructorBaseTypeSyntax joined =
            original.WithType(original.Type.WithoutTrailingTrivia())
                .WithArgumentList(original.ArgumentList.WithLeadingTrivia());

        walker.UpdateKey(original, joined);

        await Assert.That(
            walker.IsMaxLineLengthExceeded(joined.ArgumentList, joined.ArgumentList, options)
        ).IsTrue();
    }

    [Test]
    public async Task Parentless_nodes_and_tokens_keep_root_indentation_and_leading_node_placement()
    {
        CompilationUnitSyntax original =
            CSharpSyntaxTree.ParseText(
                """
                using System;
                """
            ).GetCompilationUnitRoot();

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        CompilationUnitSyntax replacement =
            original.ReplaceNode(
                original.Usings[0].NamespaceOrType,
                SyntaxFactory.ParseName("System.Text")
            );

        SyntaxToken originalToken = SyntaxFactory.Identifier("Original");
        SyntaxToken replacementToken = SyntaxFactory.Identifier("Replacement");

        walker.UpdateKey(original, replacement);
        walker.UpdateKey(originalToken, replacementToken);

        await Assert.That(replacement.Parent).IsNull();
        await Assert.That(replacementToken.Parent).IsNull();
        await Assert.That(walker.IsLeading(replacement)).IsTrue();
        await Assert.That(walker.GetIndentCount(replacement)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(replacementToken)).IsEqualTo(0u);
    }
}
