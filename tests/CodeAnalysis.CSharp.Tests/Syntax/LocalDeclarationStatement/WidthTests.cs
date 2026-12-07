using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.LocalDeclarationStatement;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(LocalDeclarationStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 32,
            ExplicitUniqueAttribute = "Initializer split suffices"
        )
    ]
    public Task Fix_initializer_split_precedes_declaration_move_and_suffices() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        const string Message ↓= "abc"↑;
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        const string Message =
                            "abc";
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(LocalDeclarationStatementSyntax),
            typeof(GlobalStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            ExplicitUniqueAttribute = "Initializer split is insufficient"
        )
    ]
    public Task Fix_declaration_moves_below_await_using_and_stops_when_lines_fit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .AsConsoleApplication()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                var s =
                    System.IO.Stream.Null;

                ↓await using System.IO.Stream t = s;↑
                """,
                """
                var s =
                    System.IO.Stream.Null;

                await using
                    System.IO.Stream t = s;
                """
            );

    [Test]
    [
        TestArea(
            typeof(LocalDeclarationStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 24
        )
    ]
    public Task Fix_declaration_moves_below_const_when_value_is_already_separated() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓const int Value =
                            1;↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        const
                            int Value =
                                1;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(LocalDeclarationStatementSyntax),
            typeof(GlobalStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 10
        )
    ]
    public Task Fix_top_level_using_moves_below_await_after_declaration_while_still_over_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .AsConsoleApplication()
            .WithMaxLineLength(10)
            .VerifyAsync(
                """
                var s =
                    System.IO.Stream.Null;

                ↓await using var t =
                    s;↑
                """,
                """
                var s =
                    System.IO.Stream.Null;

                await
                    using
                    var t =
                        s;
                """
            );
}
