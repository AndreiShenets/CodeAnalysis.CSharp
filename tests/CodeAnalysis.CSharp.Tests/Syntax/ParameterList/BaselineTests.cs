using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ParameterList;

public class BaselineTests
{
    [Test]
    public async Task GetIndentCount_for_attached_list_uses_detached_type_parameter_component_start()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M
                        <T,
                U>(
                int value
                ) { }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(node.ParameterList))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(node.TypeParameterList))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(node))
            .IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_list_tokens_uses_opener_entries_and_closer_levels()
    {
        ParameterListSyntax list =
            CSharpSyntaxTree.ParseFirst<ParameterListSyntax>(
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list.CloseParenToken))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(list.Parameters.GetSeparator(0)))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(list.Parameters.GetSeparator(1)))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(list.OpenParenToken))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(list.Parameters[0].Identifier))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(list))
            .IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_delegate_list_uses_namespace_member_baseline()
    {
        ParameterListSyntax list =
            CSharpSyntaxTree.ParseFirst<ParameterListSyntax>(
                """
                namespace N
                {
                    delegate void D(
                        int value
                    );
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(list.Parameters[0]))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(list.CloseParenToken))
            .IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_top_level_local_function_list_uses_zero_baseline()
    {
        ParameterListSyntax list =
            CSharpSyntaxTree.ParseFirst<ParameterListSyntax>(
                """
                void Local(
                    int value
                ) { }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list))
            .IsEqualTo(0u);

        await Assert.That(baselines.GetBaseline(list.Parameters[0]))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(list.CloseParenToken))
            .IsEqualTo(0u);
    }

    [Test]
    public async Task GetIndentCount_for_primary_constructor_list_uses_type_name_baseline()
    {
        ParameterListSyntax list =
            CSharpSyntaxTree.ParseFirst<ParameterListSyntax>(
                """
                namespace N
                {
                    class C(
                        int value
                    ) { }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(list.Parameters[0]))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(list.CloseParenToken))
            .IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_parenthesized_lambda_list_uses_assigned_value_baseline()
    {
        ParameterListSyntax list =
            CSharpSyntaxTree.ParseFirst<ParameterListSyntax>(
                """
                class C
                {
                    System.Action<int> action =
                        (
                            int value
                        ) => { };
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(list.Parameters[0]))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(list.CloseParenToken))
            .IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_anonymous_method_list_uses_delegate_expression_baseline()
    {
        ParameterListSyntax list =
            CSharpSyntaxTree.ParseFirst<ParameterListSyntax>(
                """
                class C
                {
                    System.Action<int> action =
                        delegate(
                            int value
                        ) { };
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(list.Parameters[0]))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(list.CloseParenToken))
            .IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_extension_block_list_uses_extension_header_baseline()
    {
        ParameterListSyntax list =
            CSharpSyntaxTree.ParseFirst<ParameterListSyntax>(
                """
                static class Extensions
                {
                    extension(
                        string value
                    )
                    { }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(list.Parameters[0]))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(list.CloseParenToken))
            .IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_constructor_list_uses_member_baseline()
    {
        ParameterListSyntax list =
            CSharpSyntaxTree.ParseFirst<ParameterListSyntax>(
                """
                class C
                {
                    C(
                        int value
                    ) { }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(list.Parameters[0]))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(list.CloseParenToken))
            .IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_operator_list_uses_operator_token_baseline()
    {
        ParameterListSyntax list =
            CSharpSyntaxTree.ParseFirst<ParameterListSyntax>(
                """
                class C
                {
                    public static C operator +(
                        C value
                    ) => value;
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(list.Parameters[0]))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(list.CloseParenToken))
            .IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_conversion_list_uses_conversion_type_baseline()
    {
        ParameterListSyntax list =
            CSharpSyntaxTree.ParseFirst<ParameterListSyntax>(
                """
                class C
                {
                    public static implicit operator int(
                        C value
                    ) => 0;
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(list.Parameters[0]))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(list.CloseParenToken))
            .IsEqualTo(1u);
    }
}
