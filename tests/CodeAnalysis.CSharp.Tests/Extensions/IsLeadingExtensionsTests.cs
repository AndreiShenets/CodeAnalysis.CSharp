using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public class IsLeadingExtensionsTests
{
    [Test]
    public async Task IsLeading_returns_false_for_non_leading_node()
    {
        EqualsValueClauseSyntax node =
            CSharpSyntaxTree.ParseFirst<EqualsValueClauseSyntax>(
                """
                class C
                {
                    void M()
                    {
                        var value = 1;
                    }
                }
                """
            );

        await Assert.That(node.IsLeading(CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task IsLeading_returns_false_for_non_leading_node_because_of_trailing_comment()
    {
        EqualsValueClauseSyntax node =
            CSharpSyntaxTree.ParseFirst<EqualsValueClauseSyntax>(
                """
                class C
                {
                    void M()
                    {
                        var value/*multi
                line comment */ = 1;
                    }
                }
                """
            );

        await Assert.That(node.IsLeading(CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task IsLeading_returns_false_for_non_leading_node_because_of_own_comment()
    {
        EqualsValueClauseSyntax node =
            CSharpSyntaxTree.ParseFirst<EqualsValueClauseSyntax>(
                """
                class C
                {
                    void M()
                    {
                        var value
                            /*multi
                            line comment */ = 1;
                    }
                }
                """
            );

        await Assert.That(node.IsLeading(CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task IsLeading_returns_true_for_leading_node()
    {
        LocalDeclarationStatementSyntax node =
            CSharpSyntaxTree.ParseFirst<LocalDeclarationStatementSyntax>(
                """
                class C
                {
                    void M()
                    {
                        var value = 1;
                    }
                }
                """
            );

        await Assert.That(node.IsLeading(CancellationToken.None)).IsTrue();
    }

    [Test]
    public async Task IsLeading_returns_true_for_leading_node_with_comments()
    {
        LocalDeclarationStatementSyntax node =
            CSharpSyntaxTree.ParseFirst<LocalDeclarationStatementSyntax>(
                """
                class C
                {
                    void M()
                    {
                        // a comment
                        var value = 1;
                    }
                }
                """
            );

        await Assert.That(node.IsLeading(CancellationToken.None)).IsTrue();
    }

    [Test]
    public async Task IsLeading_returns_true_for_leading_node_at_position_zero()
    {
        EqualsValueClauseSyntax node =
            CSharpSyntaxTree.ParseFirst<EqualsValueClauseSyntax>(
                """
                class C
                {
                    void M()
                    {
                        var value/*multi
                line comment */
                = 1;
                    }
                }
                """
            );

        await Assert.That(node.IsLeading(CancellationToken.None)).IsTrue();
    }

    [Test]
    public async Task IsLeading_returns_true_for_leading_node_with_comments_at_position_zero()
    {
        EqualsValueClauseSyntax node =
            CSharpSyntaxTree.ParseFirst<EqualsValueClauseSyntax>(
                """
                class C
                {
                    void M()
                    {
                        var value/*multi
                line comment */
                // Own comments, first position
                = 1;
                    }
                }
                """
            );

        await Assert.That(node.IsLeading(CancellationToken.None)).IsTrue();
    }

    [Test]
    public async Task IsLeading_returns_true_for_column_zero_node_after_directive()
    {
        FieldDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<FieldDeclarationSyntax>(
                """
                class C
                {
                #nullable enable
                int value;
                }
                """
            );

        await Assert.That(node.IsLeading(CancellationToken.None)).IsTrue();
    }

    [Test]
    public async Task IsLeading_returns_true_for_column_zero_node_after_documentation_comment()
    {
        FieldDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<FieldDeclarationSyntax>(
                """
                class C
                {
                /// <summary>Value.</summary>
                int value;
                }
                """
            );

        await Assert.That(node.IsLeading(CancellationToken.None)).IsTrue();
    }
}
