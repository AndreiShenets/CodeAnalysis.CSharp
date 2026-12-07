using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FixedStatement;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(FixedStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.At,
            Items = ItemCount.Single,
            MaxLineLength = 34
        )
    ]
    public Task No_diagnostic_for_header_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithAllowUnsafe()
            .WithMaxLineLength(34)
            .VerifyAsync(
                """
                class C
                {
                    int[] values;

                    unsafe void M()
                    {
                        fixed (int* item = values)
                            return;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FixedStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 33
        )
    ]
    public Task Fix_header_one_above_limit_breaks_after_open_paren_and_before_close_paren() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .WithMaxLineLength(33)
            .VerifyAsync(
                """
                class C
                {
                    int[] values;

                    unsafe void M()
                    {
                        ↓fixed (int* item = values)
                            return;↑
                    }
                }
                """,
                """
                class C
                {
                    int[] values;

                    unsafe void M()
                    {
                        fixed (
                            int* item = values
                        )
                            return;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FixedStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 26
        )
    ]
    public Task No_diagnostic_for_unavoidable_declaration_width_after_break() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithAllowUnsafe()
            .WithMaxLineLength(26)
            .VerifyAsync(
                """
                class C
                {
                    unsafe void M(int[] a)
                    {
                        fixed (
                            int* pointerToTheFirstElement =
                                a
                        )
                            return;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FixedStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 38,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_guarded_open_paren_with_overwidth_declaration_places_split_value_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                class C
                {
                    unsafe void M(int[] longValues)
                    {
                        ↓fixed // keep
                        (int* pointer = longValues)
                            *pointer = 0;↑
                    }
                }
                """,
                """
                class C
                {
                    unsafe void M(int[] longValues)
                    {
                        fixed // keep
                            (
                                int* pointer =
                                    longValues
                            )
                            *pointer = 0;
                    }
                }
                """
            );
}
