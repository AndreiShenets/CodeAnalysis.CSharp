using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.DelegateDeclaration;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_attribute_separation_stops_before_identifier_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓[System.Obsolete] delegate void LongName();↑
                """,
                """
                [System.Obsolete]
                delegate void LongName();
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 20,
            Items = ItemCount.Single
        )
    ]
    public Task No_diagnostic_for_unbreakable_constraint_without_ineffective_header_moves() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                delegate void D<T>()
                    where T
                        : System.IDisposable;
                """
            );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 49,
            Items = ItemCount.Single
        )
    ]
    public Task No_diagnostic_for_section_at_exact_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(49)
            .VerifyAsync(
                """
                delegate void D<T>(string value) where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 48,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_section_one_above_limit_stops_before_earlier_header_reductions() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(48)
            .VerifyAsync(
                """
                ↓delegate void D<T>(string value) where T : class;↑
                """,
                """
                delegate void D<T>(string value)
                    where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_rightmost_clause_width_keeps_fitting_left_clause_and_parameters_inline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓delegate void D<T, U>(T first, U second) where T : class where U : class, System.IDisposable, new();↑
                """,
                """
                delegate void D<T, U>(T first, U second)
                    where T : class
                    where U
                        : class,
                            System.IDisposable,
                            new();
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_parameters_stop_width_before_identifier_and_generic_splitting() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓delegate void D<T, U>(T first, U second) where T : class where U : class;↑
                """,
                """
                delegate void D<T, U>(
                    T first,
                    U second
                )
                    where T : class
                    where U : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_identifier_width_stops_before_return_type_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓delegate System.Action LongDelegateName();↑
                """,
                """
                delegate System.Action
                    LongDelegateName();
                """
            );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 38,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_whole_return_type_after_identifier_without_splitting_modifiers() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                ↓public delegate System.Collections.IEnumerator D();↑
                """,
                """
                public delegate
                    System.Collections.IEnumerator
                    D();
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_generic_splitting_is_last_and_keeps_prior_identifier_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓delegate void D<TFirstName, TSecondName>();↑
                """,
                """
                delegate void
                    D<
                        TFirstName,
                        TSecondName
                    >();
                """
            );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_identifier_movement_rebases_attached_parameters_and_constraint_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓delegate System.Action LongDelegate<T>(T value) where T : class;↑
                """,
                """
                delegate System.Action
                    LongDelegate<T>(T value)
                        where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 20,
            Items = ItemCount.Empty
        )
    ]
    public Task No_diagnostic_for_exhausted_identifier_width_or_standalone_semicolon() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                delegate void
                    UnavoidablyLongDelegateName()
                ;
                """
            );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 46,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_trailing_comment_width_stops_after_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(46)
            .VerifyAsync(
                """
                ↓delegate void D<T>() where T : class;↑ // suffix
                """,
                """
                delegate void D<T>()
                    where T : class; // suffix
                """
            );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 14,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_delegate_keyword_moves_after_return_type_keeping_first_modifier() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(14)
            .VerifyAsync(
                """
                ↓public delegate System.Collections.IEnumerator D();↑
                """,
                """
                public
                    delegate
                    System.Collections.IEnumerator
                    D();
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Empty,
            ExplicitUniqueAttribute = "Width applies after the empty-interior join"
        )
    ]
    public Task Fix_overlong_line_after_empty_parameter_join_applies_section_then_name_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓delegate void LongDelegate<T>(
                ) where T : class;↑
                """,
                """
                delegate void
                    LongDelegate<T>()
                        where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            ExplicitUniqueAttribute = "Parameter opener join precedes width"
        )
    ]
    public Task Fix_overlong_line_after_parameter_opener_join_chops_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓delegate void LongDelegate
                    (int first, int second);↑
                """,
                """
                delegate void LongDelegate(
                    int first,
                    int second
                );
                """
            );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 20
        )
    ]
    public Task Fix_moved_delegate_name_places_type_parameters_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                ↓delegate void LongDelegate<T>(
                ) where T : class;↑
                """,
                """
                delegate void
                    LongDelegate<
                        T
                    >()
                        where T
                            : class;
                """
            );
}
