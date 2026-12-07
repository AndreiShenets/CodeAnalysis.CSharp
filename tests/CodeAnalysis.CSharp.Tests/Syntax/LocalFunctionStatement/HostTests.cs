using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.LocalFunctionStatement;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(LocalFunctionStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_preformatted_multiline_parameter_list_moves_attached_body_and_separates_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓[System.Obsolete] void Local(
                            int value
                        ) {
                            System.Console.WriteLine(value);
                        }↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        [System.Obsolete]
                        void Local(
                            int value
                        )
                        {
                            System.Console.WriteLine(value);
                        }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(LocalFunctionStatementSyntax),
            typeof(GlobalStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_top_level_local_function_uses_root_statement_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                System.Console.WriteLine();

                ↓[System.Obsolete] static void Local<T>()
                where T : class { }↑
                """,
                """
                System.Console.WriteLine();

                [System.Obsolete]
                static void Local<T>()
                    where T : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(LocalFunctionStatementSyntax),
            typeof(AccessorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_nested_locals_under_accessor_use_their_own_statement_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    int P
                    {
                        get
                        {
                            ↓int Outer() {
                                int Inner<T>()
                            where T : class => 0;

                                return Inner<object>();
                            }↑

                            return Outer();
                        }
                    }
                }
                """,
                """
                class C
                {
                    int P
                    {
                        get
                        {
                            int Outer()
                            {
                                int Inner<T>()
                                    where T : class
                                    => 0;

                                return Inner<object>();
                            }

                            return Outer();
                        }
                    }
                }
                """
            );
}
