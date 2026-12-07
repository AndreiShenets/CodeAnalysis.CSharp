using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CatchDeclaration;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(CatchDeclarationSyntax),
            typeof(CatchClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_inline_separated_and_guarded_declarations() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    try
                    { }
                    catch (System.InvalidOperationException)
                    { }
                    catch (System.ArgumentException e)
                    { }
                    catch (
                        System.FormatException e
                    )
                    { }
                    catch // keep
                        (
                            System.Exception e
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
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_name_break_joins_and_close_paren_break_separates_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    try
                    { }
                    catch ↓(System.InvalidOperationException

                        e)↑
                    { }
                    catch ↓(System.Exception e
                    )↑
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
                    catch (System.InvalidOperationException e)
                    { }
                    catch (
                        System.Exception e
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
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_authored_open_paren_break_uses_declaration_baselines_and_separates_close_paren() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    try
                    { }
                    catch ↓(

                                System.InvalidOperationException e)↑
                    { }
                    catch ↓(
                        System.Exception e
                            )↑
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
                    catch (
                        System.Exception e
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
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_multiline_type_expands_declaration_without_changing_type_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class E<T> : System.Exception
            {
            }

            class C
            {
                void M()
                {
                    try
                    { }
                    catch ↓(E<
                            int
                        > e)↑
                    { }
                }
            }
            """,
            """
            class E<T> : System.Exception
            {
            }

            class C
            {
                void M()
                {
                    try
                    { }
                    catch (
                        E<
                            int
                        > e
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
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_comment_after_type_or_before_close_paren_expands_declaration_and_continues_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    try
                    { }
                    catch ↓(System.InvalidOperationException // keep
                        e)↑
                    { }
                    catch ↓(System.Exception e // keep
                    )↑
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
                        System.InvalidOperationException // keep
                            e
                    )
                    { }
                    catch (
                        System.Exception e // keep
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
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_guarded_open_paren_level_is_the_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    try
                    { }
                    catch // keep
                        ↓(
                        System.Exception e)↑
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
                    catch // keep
                        (
                            System.Exception e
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
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_inside_declaration_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    try
                    { }
                    catch ↓(	System.FormatException  e )↑
                    { }
                    catch ↓( System.Exception )↑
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
                    catch (System.FormatException e)
                    { }
                    catch (System.Exception)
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
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_before_catch_identifier() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    try
                    { }
                    catch ↓(System.Exception@error)↑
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
                    catch (System.Exception @error)
                    { }
                }
            }
            """
        );
}
