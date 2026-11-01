using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public class ClassDeclarationSyntaxExtensionsTests
{
    [Test]
    public async Task Attribute_exterior_placement_preserves_noncanonical_list_interiors()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                [System.Obsolete(
                 "exact")] [System.CLSCompliant(false)] class C<T> where T : class { }
                """
            );

        (ClassDeclarationSyntax result, bool changed) =
            node.ReformatAttributeSequence(
                new FormattingOptions(120, IndentStyle.Space, 4, EndOfLine.Infer),
                0,
                SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        await Assert.That(changed).IsTrue();
        await Assert.That(result.ToFullString()).IsEqualTo(
            """
            [System.Obsolete(
             "exact")]
            [System.CLSCompliant(false)]
            class C<T> where T : class { }
            """
        );
        await Assert.That(result.AttributeLists[0].ToString()).IsEqualTo(node.AttributeLists[0].ToString());
        await Assert.That(result.AttributeLists[1].ToString()).IsEqualTo(node.AttributeLists[1].ToString());
    }

    // Direct operation: unlike composed Verify tests, this can prove that class section placement
    // leaves noncanonical attribute/list/member interiors untouched rather than repairing them itself.
    [Test]
    public async Task Constraint_placement_preserves_all_delegated_interiors_and_final_exterior()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                [System.Obsolete(
                 "exact")]
                class C<T>(int first,
                 int second)
                where T : class,
                new() /* final */

                  { int P =>
                1; }
                """
            );

        (ClassDeclarationSyntax result, bool changed) =
            node.ReformatConstraintSection(
                new FormattingOptions(120, IndentStyle.Space, 4, EndOfLine.Infer),
                1,
                SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        await Assert.That(changed).IsTrue();
        await Assert.That(result.ToFullString()).IsEqualTo(
            """
            [System.Obsolete(
             "exact")]
            class C<T>(int first,
             int second)
                where T : class,
            new() /* final */

              { int P =>
            1; }
            """
        );
        await Assert.That(result.AttributeLists.ToFullString()).IsEqualTo(node.AttributeLists.ToFullString());
        await Assert.That(result.ParameterList!.ToFullString()).IsEqualTo(node.ParameterList!.ToFullString());
        await Assert.That(result.ConstraintClauses[0].ToString()).IsEqualTo(node.ConstraintClauses[0].ToString());
        await Assert.That(result.Members.ToFullString()).IsEqualTo(node.Members.ToFullString());
    }

    [Test]
    public async Task Constraint_placement_uses_explicit_baseline_independently_of_parent()
    {
        ClassDeclarationSyntax rootClass =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                class C<T>
                where T : class;
                """
            );

        ClassDeclarationSyntax namespaceClass =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                namespace N {
                class C<T>
                where T : class;
                }
                """
            );

        FormattingOptions options = new(120, IndentStyle.Space, 4, EndOfLine.Infer);

        (ClassDeclarationSyntax rootResult, bool rootChanged) =
            rootClass.ReformatConstraintSection(options, 2, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        (ClassDeclarationSyntax namespaceResult, bool namespaceChanged) =
            namespaceClass.ReformatConstraintSection(options, 2, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(rootChanged).IsTrue();
        await Assert.That(namespaceChanged).IsTrue();
        await Assert.That(namespaceResult.ConstraintClauses.ToFullString()).IsEqualTo(rootResult.ConstraintClauses.ToFullString());
        await Assert.That(rootResult.ToFullString()).IsEqualTo(
            """
            class C<T>
                    where T : class;
            """
        );
    }
}
