using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FixedStatement;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(FixedStatementSyntax),
            typeof(UnsafeStatementSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_fixed_in_top_level_unsafe_block_chops_embedded_statement_from_block_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .AsConsoleApplication()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe
                {
                    int[] a = new int[1];

                    ↓fixed (int* p = a) *p = args.Length;↑
                }
                """,
                """
                unsafe
                {
                    int[] a = new int[1];

                    fixed (int* p = a)
                        *p = args.Length;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FixedStatementSyntax),
            typeof(WhileStatementSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_fixed_nested_in_unbraced_while_uses_outer_body_level_as_its_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    unsafe void M(bool a, int[] b)
                    {
                        while (a)
                            ↓fixed (int* p = b) *p = 0;↑
                    }
                }
                """,
                """
                class C
                {
                    unsafe void M(bool a, int[] b)
                    {
                        while (a)
                            fixed (int* p = b)
                                *p = 0;
                    }
                }
                """
            );
}
