using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CatchDeclaration;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(CatchDeclarationSyntax),
            typeof(CatchClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            Items = ItemCount.Single,
            MaxLineLength = 50
        )
    ]
    public Task No_diagnostic_for_declaration_line_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        try
                        { }
                        catch (System.InvalidOperationException e)
                        { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(CatchDeclarationSyntax),
            typeof(CatchClauseSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 49
        )
    ]
    public Task Fix_declaration_line_one_above_limit_breaks_after_open_paren_and_before_close_paren() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(49)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        try
                        { }
                        catch ↓(System.InvalidOperationException e)↑
                        { }
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        try
                        { }
                        catch (
                            System.InvalidOperationException e
                        )
                        { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(CatchDeclarationSyntax),
            typeof(CatchClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 40,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_over_width_guarded_open_paren_line() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        try
                        { }
                        catch // keep
                            (System.InvalidOperationException e)
                        { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(CatchDeclarationSyntax),
            typeof(CatchClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 40
        )
    ]
    public Task No_diagnostic_for_unavoidable_width_after_declaration_breaks() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        try
                        { }
                        catch (
                            System.InvalidOperationException e
                        )
                        { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(CatchDeclarationSyntax),
            typeof(CatchClauseSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_chopping_generic_exception_type_expands_header_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class E<T> : System.Exception { }

            class C
            {
                void M()
                {
                    try
                    { }
                    catch ↓(E<(long First, long Second, long Third, long Fourths)> e)↑
                    { }
                }
            }
            """,
            """
            class E<T> : System.Exception { }

            class C
            {
                void M()
                {
                    try
                    { }
                    catch (
                        E<
                            (
                                long First,
                                long Second,
                                long Third,
                                long Fourths
                            )
                        > e
                    )
                    { }
                }
            }
            """
        );
}
