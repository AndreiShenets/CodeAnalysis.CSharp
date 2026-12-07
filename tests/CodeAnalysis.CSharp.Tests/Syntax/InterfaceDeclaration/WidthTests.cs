using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.InterfaceDeclaration;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_attribute_separation_stops_threshold_before_body_and_constraint_moves() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)] interface I<T> where T : class { }↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                interface I<T> where T : class { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(InterfaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            MaxLineLength = 35
        )
    ]
    public Task No_diagnostic_for_compact_body_one_below_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                interface I<T> where T : class { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(InterfaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 34
        )
    ]
    public Task No_diagnostic_for_compact_body_at_exact_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(34)
            .VerifyAsync(
                """
                interface I<T> where T : class { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(InterfaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 33
        )
    ]
    public Task Fix_body_width_stops_before_constraint_section_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(33)
            .VerifyAsync(
                """
                ↓interface I<T> where T : class { }↑
                """,
                """
                interface I<T> where T : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 50,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_whole_section_width_preserves_fitting_clause_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓interface I<T, U> where T : class where U : class, System.IDisposable, new() { }↑
                """,
                """
                interface I<T, U>
                    where T : class
                    where U : class, System.IDisposable, new()
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_only_overlong_clause_expands_after_body_and_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓interface I<T, U> where T : class where U : class, System.IDisposable, new() { }↑
                """,
                """
                interface I<T, U>
                    where T : class
                    where U
                        : class,
                            System.IDisposable,
                            new()
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 42,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_section_placement_stops_before_base_list_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(42)
            .VerifyAsync(
                """
                interface IFirst { }
                interface ISecond { }

                ↓interface I<T> : IFirst, ISecond where T : class { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }

                interface I<T> : IFirst, ISecond
                    where T : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 28,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_whole_base_list_placement_stops_before_entry_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                interface IFirst { }
                interface ISecond { }

                ↓interface I<T> : IFirst, ISecond where T : class { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }

                interface I<T>
                    : IFirst, ISecond
                    where T : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_base_entry_chopping_follows_whole_list_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓interface I : System.IDisposable, System.ICloneable { }↑
                """,
                """
                interface I
                    : System.IDisposable,
                        System.ICloneable
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(InterfaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 32
        )
    ]
    public Task Fix_identifier_movement_rebases_base_list_and_constraints() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                ↓public partial interface LongName<T> : System.IDisposable where T : class;↑
                """,
                """
                public partial interface
                    LongName<T>
                        : System.IDisposable
                        where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_type_parameter_width_follows_identifier_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓public interface I<TFirstParameter, TSecondParameter>;↑
                """,
                """
                public interface
                    I<
                        TFirstParameter,
                        TSecondParameter
                    >;
                """
            );

    [Test]
    [
        TestArea(
            typeof(InterfaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 25
        )
    ]
    public Task Fix_required_indentation_before_measuring_constraint_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                ↓interface I<T>
                                where T : class { }↑
                """,
                """
                interface I<T>
                    where T : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(InterfaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 20
        )
    ]
    public Task Fix_exhausted_name_and_constraint_width_still_moves_keyword() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                ↓public partial interface
                    AnUnavoidablyLongInterfaceName<
                        AnUnavoidablyLongTypeParameter
                    >
                        where AnUnavoidablyLongTypeParameter
                            : System.IDisposable
                { }↑
                """,
                """
                public partial
                    interface
                    AnUnavoidablyLongInterfaceName<
                        AnUnavoidablyLongTypeParameter
                    >
                        where AnUnavoidablyLongTypeParameter
                            : System.IDisposable
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(InterfaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 10
        )
    ]
    public Task Fix_keyword_and_every_modifier_after_the_first_move_right_to_left() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(10)
            .VerifyAsync(
                """
                ↓public partial interface I;↑
                """,
                """
                public
                    partial
                    interface
                    I;
                """
            );

    [Test]
    [
        TestArea(
            typeof(InterfaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 35,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task Fix_trailing_header_comment_contributes_width_and_remains_with_constraint() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓interface I<T> where T : class /* This explanation remains unavoidably overlong. */ { }↑
                """,
                """
                interface I<T>
                    where T
                        : class /* This explanation remains unavoidably overlong. */
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 36,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_joinable_entry_break_measures_base_placement_as_joined() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                class C
                {
                    ↓interface D : IBase
                        <int>, System.IDisposable
                    {
                        void N();
                    }↑

                    interface IBase<T> { }
                }
                """,
                """
                class C
                {
                    interface D
                        : IBase<int>,
                            System.IDisposable
                    {
                        void N();
                    }

                    interface IBase<T> { }
                }
                """
            );
}
