using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.AttributeList;

public class WalkerTests
{
    [Test]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public async Task GetIndentCount_for_inline_target_keeps_flat_entry_and_header_baselines()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    [return: System.Diagnostics.CodeAnalysis.MaybeNull,
                System.Diagnostics.CodeAnalysis.NotNull
                ]
                public
                string M() => "";
                }
                """
            );

        AttributeListSyntax list = method.AttributeLists[0];
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(list.Target)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(list.Attributes[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list.Attributes[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list.Attributes.GetSeparator(0))).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list.CloseBracketToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(method.Modifiers[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(method.ReturnType)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_detached_target_uses_two_entry_levels_and_host_closer()
    {
        AttributeListSyntax list =
            CSharpSyntaxTree.ParseFirst<AttributeListSyntax>(
                """
                [
                assembly: System.CLSCompliant(true)
                , System.Reflection.AssemblyTitle("")
                ]
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(list)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(list.OpenBracketToken)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(list.Target)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(list.Target!.Identifier)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(list.Attributes[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list.Attributes[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list.Attributes.GetSeparator(0))).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list.CloseBracketToken)).IsEqualTo(0u);
        await Assert.That(walker.GetLeadingTriviaIndentCount(list.CloseBracketToken)).IsEqualTo(0u);
    }

    [Test]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public async Task GetIndentCount_for_attributed_parameter_header_returns_to_entry_start()
    {
        ParameterSyntax parameter =
            CSharpSyntaxTree.ParseFirst<ParameterSyntax>(
                """
                class C
                {
                    void M(
                        [System.Runtime.InteropServices.In]
                [System.Runtime.InteropServices.Out]
                ref int value
                    ) { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(parameter)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(parameter.AttributeLists[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(parameter.AttributeLists[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(parameter.Modifiers[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(parameter.Type)).IsEqualTo(2u);
    }

    [Test]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public async Task GetIndentCount_for_attributed_type_parameter_header_returns_to_entry_start()
    {
        TypeParameterSyntax parameter =
            CSharpSyntaxTree.ParseFirst<TypeParameterSyntax>(
                """
                interface I<
                    [System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(0)]
                out T
                > { }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(parameter)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(parameter.AttributeLists[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(parameter.VarianceKeyword)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(parameter.Identifier)).IsEqualTo(1u);
    }

    [Test]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public async Task GetIndentCount_for_attributed_lambda_header_does_not_add_a_level()
    {
        ParenthesizedLambdaExpressionSyntax lambda =
            CSharpSyntaxTree.ParseFirst<ParenthesizedLambdaExpressionSyntax>(
                """
                class C
                {
                    System.Action action =
                        [System.Obsolete]
                () => { };
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(lambda)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lambda.AttributeLists[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lambda.ParameterList)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(lambda.ParameterList.OpenParenToken)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_root_attribute_interiors_uses_root_baseline()
    {
        CompilationUnitSyntax root =
            CSharpSyntaxTree.ParseText(
                """
                [assembly: System.CLSCompliant(true)]
                [module: System.Security.UnverifiableCode]
                class C { }
                """
            ).GetCompilationUnitRoot();

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        foreach (AttributeListSyntax list in root.AttributeLists)
        {
            await Assert.That(walker.GetIndentCount(list.Target)).IsEqualTo(0u);
            await Assert.That(walker.GetIndentCount(list.Attributes[0])).IsEqualTo(1u);
            await Assert.That(walker.GetIndentCount(list.CloseBracketToken)).IsEqualTo(0u);
        }
    }

    [Test]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public async Task GetIndentCount_for_member_accessor_and_local_function_lists_uses_host_start()
    {
        CompilationUnitSyntax root =
            CSharpSyntaxTree.ParseText(
                """
                class A : System.Attribute { }
                namespace N
                {
                    [A] class C
                    {
                        [A] int field;
                        [A] int Property
                        {
                            [A] get => 0;
                        }
                        [A] void M()
                        {
                            [A] void Local() { }
                        }
                        enum E
                        {
                            [A] Value
                        }
                    }
                }
                """
            ).GetCompilationUnitRoot();

        AttributeListSyntax[] lists = root.DescendantNodes().OfType<AttributeListSyntax>().ToArray();
        uint[] expected = [1, 2, 2, 3, 2, 3, 3];
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        for (int index = 0; index < lists.Length; index++)
        {
            AttributeListSyntax list = lists[index];
            await Assert.That(walker.GetIndentCount(list)).IsEqualTo(expected[index]);
            await Assert.That(walker.GetIndentCount(list.Attributes[0])).IsEqualTo(expected[index] + 1);
            await Assert.That(walker.GetIndentCount(list.CloseBracketToken)).IsEqualTo(expected[index]);
        }
    }

    [Test]
    public async Task UpdateKey_preserves_list_context_and_detached_target_offsets()
    {
        AttributeListSyntax list =
            CSharpSyntaxTree.ParseFirst<AttributeListSyntax>(
                """
                [
                    assembly: System.CLSCompliant(true)
                ]
                """
            );

        AttributeListSyntax replacement =
            list.WithCloseBracketToken(list.CloseBracketToken.WithLeadingTrivia(SyntaxFactory.Whitespace("    ")));

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        walker.UpdateKey(list, replacement);

        await Assert.That(walker.GetIndentCount(replacement)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(replacement.Target)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(replacement.Attributes[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement.CloseBracketToken)).IsEqualTo(0u);
    }

    [Test]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public async Task UpdateKey_recalculates_attribute_baselines_after_containing_entry_movement()
    {
        ParameterListSyntax list =
            CSharpSyntaxTree.ParseFirst<ParameterListSyntax>(
                """
                class C
                {
                    void M([System.Runtime.InteropServices.In] int value) { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(list.Parameters[0].AttributeLists[0])).IsEqualTo(1u);

        ParameterListSyntax replacement =
            list.WithOpenParenToken(list.OpenParenToken.WithTrailingTrivia(SyntaxFactory.LineFeed));

        walker.UpdateKey(list, replacement);
        ParameterSyntax parameter = replacement.Parameters[0];
        AttributeListSyntax attribute = parameter.AttributeLists[0];

        await Assert.That(walker.GetIndentCount(parameter)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(attribute)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(attribute.Attributes[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(attribute.CloseBracketToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(parameter.Type)).IsEqualTo(2u);
    }
}
