using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests;

public class ReplacementContextTests
{
    [Test]
    public async Task Node_replacements_preserve_current_parent_context_across_repeated_and_unchanged_registration()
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

        await Assert.That(walker.GetContextPart(original).AsNode()).IsEqualTo(original);
        await Assert.That(walker.IsLeading(original)).IsFalse();
        await Assert.That(first.Parent).IsNull();
        await Assert.That(second.Parent).IsNull();

        walker.UpdateKey(original, first);
        walker.UpdateKey(first, first);
        walker.UpdateKey(first, second);

        await Assert.That(walker.GetIndentCount(second)).IsEqualTo(indentCount);

        SyntaxNodeOrToken context = walker.GetContextPart(second);

        await Assert.That(context.Parent is NamespaceDeclarationSyntax).IsTrue();
        await Assert.That(context.ToFullString()).IsEqualTo(second.ToFullString());
        await Assert.That(context.Parent!.ToFullString()).IsEqualTo(
            """
            namespace N { using Alias = System.Int64; struct S { } }
            """
        );

        await Assert.That(walker.IsLeading(second)).IsFalse();
        await Assert.That(second.Parent).IsNull();
        await Assert.That(declaration.ToFullString()).IsEqualTo(
            """
            namespace N { using Alias = System.String; struct S { } }
            """
        );
    }

    [Test]
    public async Task Token_replacements_preserve_current_parent_and_both_line_placements()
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

        SyntaxNodeOrToken inlineContext = walker.GetContextPart(replacement);
        SyntaxNodeOrToken leadingContext = walker.GetContextPart(leadingReplacement);

        await Assert.That(inlineContext.Parent is UsingDirectiveSyntax).IsTrue();
        await Assert.That(leadingContext.Parent is UsingDirectiveSyntax).IsTrue();
        await Assert.That(inlineContext.ToFullString()).IsEqualTo(replacement.ToFullString());
        await Assert.That(leadingContext.ToFullString()).IsEqualTo(leadingReplacement.ToFullString());
        await Assert.That(inlineContext.Parent!.ToFullString()).IsEqualTo(
            """
                using System;/* current */
            """
        );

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

        SyntaxNodeOrToken context = walker.GetContextPart(currentReplacement);

        await Assert.That(context.Parent is NamespaceDeclarationSyntax).IsTrue();
        await Assert.That(context.ToFullString()).IsEqualTo(currentReplacement.ToFullString());
        await Assert.That(((NamespaceDeclarationSyntax)context.Parent!).Members[0].ToString()).IsEqualTo("struct S { }");
        await Assert.That(walker.IsLeading(currentReplacement)).IsTrue();
        await Assert.That(walker.IsLeading(inlineReplacement)).IsFalse();
        await Assert.That(currentReplacement.Parent).IsNull();
    }

    [Test]
    public async Task Parentless_nodes_and_tokens_remain_their_own_context()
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

        await Assert.That(walker.GetContextPart(replacement).AsNode()).IsEqualTo(replacement);
        await Assert.That(walker.GetContextPart(replacementToken).AsToken()).IsEqualTo(replacementToken);
        await Assert.That(walker.GetContextPart(replacement).Parent).IsNull();
        await Assert.That(walker.GetContextPart(replacementToken).Parent).IsNull();
        await Assert.That(walker.IsLeading(replacement)).IsTrue();
        await Assert.That(walker.GetIndentCount(replacement)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(replacementToken)).IsEqualTo(0u);
    }
}
