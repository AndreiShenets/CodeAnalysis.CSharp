using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.MethodDeclaration.Tokens;

public class Tests
{
    [Test]
    public async Task GetIndentCount_for_attached_list_tokens_after_opaque_multiline_type_parameters()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    [System.Obsolete]
                    public void M
                        <T, /* opaque
                interior */
                U>(
                int value
                ) { }
                }
                """
            );

        StructuralHonestyIndentationWalker tokenFirst = new(CancellationToken.None);
        StructuralHonestyIndentationWalker nodeFirst = new(CancellationToken.None);

        await Assert.That(tokenFirst.GetIndentCount(node.ParameterList.CloseParenToken)).IsEqualTo(2u);
        await Assert.That(tokenFirst.GetIndentCount(node.ParameterList.Parameters[0].Identifier)).IsEqualTo(3u);
        await Assert.That(tokenFirst.GetIndentCount(node.ParameterList.OpenParenToken)).IsEqualTo(2u);
        await Assert.That(tokenFirst.GetIndentCount(node.TypeParameterList!.GetFirstToken())).IsEqualTo(2u);
        await Assert.That(tokenFirst.GetIndentCount(node.Modifiers[0])).IsEqualTo(1u);
        await Assert.That(nodeFirst.GetIndentCount(node)).IsEqualTo(1u);
        await Assert.That(nodeFirst.GetIndentCount(node.TypeParameterList)).IsEqualTo(2u);
        await Assert.That(nodeFirst.GetIndentCount(node.ParameterList.OpenParenToken)).IsEqualTo(2u);
        await Assert.That(nodeFirst.GetIndentCount(node.ParameterList.CloseParenToken)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_recalculates_moved_node_and_token_context_without_UpdateKey()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                namespace N
                {
                    class C
                    {
                        void M(
                            int value
                        ) { }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Identifier)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ParameterList.CloseParenToken)).IsEqualTo(2u);
        ClassDeclarationSyntax destination =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                class D
                {
                }
                """
            ).AddMembers(node);

        MethodDeclarationSyntax moved = (MethodDeclarationSyntax)destination.Members[0];

        await Assert.That(walker.GetIndentCount(moved.Identifier)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(moved.ParameterList.CloseParenToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(moved.ParameterList.Parameters[0].Identifier)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(moved)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.Identifier)).IsEqualTo(2u);
    }

    [Test]
    public async Task UpdateKey_preserves_replacement_method_context_and_recalculates_tokens()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                namespace N
                {
                    class C
                    {
                        void M<T>(
                            T value
                        )
                            where T : class
                        { }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        await Assert.That(walker.GetIndentCount(node.Identifier)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ParameterList.CloseParenToken)).IsEqualTo(2u);
        MethodDeclarationSyntax replacement =
            node.WithIdentifier(node.Identifier.WithLeadingTrivia(SyntaxFactory.EndOfLine("\n")));

        walker.UpdateKey(node, replacement);

        await Assert.That(walker.GetIndentCount(replacement.Identifier)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.ParameterList.OpenParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.ParameterList.CloseParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.ParameterList.Parameters[0].Identifier)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(replacement.ConstraintClauses[0].WhereKeyword)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(replacement.Body!.CloseBraceToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Identifier)).IsEqualTo(2u);
    }

    [Test]
    public async Task UpdateKey_preserves_token_context_through_attached_lists()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                namespace N
                {
                    class C
                    {
                        void
                            M<T>(
                T value
                ) { }
                    }
                }
                """
            );

        MethodDeclarationSyntax replacement = node.WithIdentifier(SyntaxFactory.Identifier("N"));
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        walker.UpdateKey(node.Identifier, replacement.Identifier);

        await Assert.That(walker.GetIndentCount(replacement.ParameterList)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.TypeParameterList)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.Identifier)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.Identifier)).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_for_same_text_tokens_keeps_ownership_and_query_order()
    {
        CompilationUnitSyntax root =
            CSharpSyntaxTree.ParseText(
                """
                class C
                {
                    void M(
                        int M
                    ) { }

                    class Nested
                    {
                        void M() { }
                    }
                }
                """
            ).GetCompilationUnitRoot();

        ClassDeclarationSyntax type = (ClassDeclarationSyntax)root.Members[0];
        MethodDeclarationSyntax first = (MethodDeclarationSyntax)type.Members[0];
        ClassDeclarationSyntax nested = (ClassDeclarationSyntax)type.Members[1];
        MethodDeclarationSyntax second = (MethodDeclarationSyntax)nested.Members[0];
        StructuralHonestyIndentationWalker tokenFirst = new(CancellationToken.None);
        StructuralHonestyIndentationWalker nodeFirst = new(CancellationToken.None);

        await Assert.That(tokenFirst.GetIndentCount(first.ParameterList.Parameters[0].Identifier)).IsEqualTo(2u);
        await Assert.That(tokenFirst.GetIndentCount(first.Identifier)).IsEqualTo(1u);
        await Assert.That(tokenFirst.GetIndentCount(second.Identifier)).IsEqualTo(2u);
        await Assert.That(tokenFirst.GetIndentCount(first.ReturnType.GetFirstToken())).IsEqualTo(1u);
        await Assert.That(tokenFirst.GetIndentCount(first)).IsEqualTo(1u);
        await Assert.That(nodeFirst.GetIndentCount(first)).IsEqualTo(1u);
        await Assert.That(nodeFirst.GetIndentCount(first.Identifier)).IsEqualTo(1u);
        await Assert.That(nodeFirst.GetIndentCount(first.ParameterList.Parameters[0].Identifier)).IsEqualTo(2u);
        await Assert.That(nodeFirst.GetIndentCount(second)).IsEqualTo(2u);
        await Assert.That(nodeFirst.GetIndentCount(second.Identifier)).IsEqualTo(2u);
        await Assert.That(tokenFirst.GetIndentCount(first.Identifier)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_owned_body_tokens_retains_header_and_arrow_exceptions()
    {
        ClassDeclarationSyntax type =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                class C
                {
                    public
                        void M()
                    {
                        return;
                    }

                    public
                        int N()
                        => // expression
                            0
                    ;
                }
                """
            );

        MethodDeclarationSyntax blockMethod = (MethodDeclarationSyntax)type.Members[0];
        MethodDeclarationSyntax arrowMethod = (MethodDeclarationSyntax)type.Members[1];
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(blockMethod.Body!.CloseBraceToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(blockMethod.Body.OpenBraceToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(arrowMethod.SemicolonToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(arrowMethod.ExpressionBody!.ArrowToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(arrowMethod.ExpressionBody.Expression.GetFirstToken())).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_for_list_tokens_uses_opener_entries_and_closer_levels()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    public
                        void M(
                int first,
                int second
                ,
                int third
                ) { }
                }
                """
            );

        ParameterListSyntax list = node.ParameterList;
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(list.CloseParenToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list.Parameters.GetSeparator(0))).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(list.Parameters.GetSeparator(1))).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(list.OpenParenToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list.Parameters[0].Identifier)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(list)).IsEqualTo(2u);
    }

    [Test]
    public async Task UpdateKey_preserves_constraint_name_component_context()
    {
        ClassDeclarationSyntax type =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                namespace N
                {
                    class C : I
                    {
                        void I.
                            M<T>()
                            where T : class
                        { }
                    }

                    interface I
                    {
                        void M<T>() where T : class;
                    }
                }
                """
            );

        MethodDeclarationSyntax node = (MethodDeclarationSyntax)type.Members[0];
        MethodDeclarationSyntax replacement = node.WithIdentifier(SyntaxFactory.Identifier("N"));
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        walker.UpdateKey(node.ExplicitInterfaceSpecifier, replacement.ExplicitInterfaceSpecifier);

        await Assert.That(walker.GetIndentCount(replacement.ConstraintClauses[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.Identifier)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ParameterList)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(3u);
    }

    [Test]
    public async Task UpdateKey_preserves_preceding_component_context_for_attached_list()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                namespace N
                {
                    class C
                    {
                        void M
                            <T,
                U>(
                int value
                ) { }
                    }
                }
                """
            );

        MethodDeclarationSyntax replacement = node.WithIdentifier(SyntaxFactory.Identifier("N"));
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        walker.UpdateKey(node.TypeParameterList, replacement.TypeParameterList);

        await Assert.That(walker.GetIndentCount(replacement.ParameterList)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(replacement.ParameterList.Parameters[0])).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(replacement.TypeParameterList)).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_for_inline_tokens_on_header_continuation()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                public
                 static unsafe void M(
                int value
                ) { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.Identifier)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Modifiers[2])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ReturnType)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ParameterList)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_continued_identifier_uses_expected_header_level()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                void
                  M() { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.Identifier)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
    }
}
