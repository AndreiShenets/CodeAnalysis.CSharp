using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ClassDeclaration;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above
    )]
    public Task Fix_constraint_section_stops_threshold_before_base_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                public class B(int value);

                public interface IFirstMarker { }
                public interface ISecondMarker { }

                ↓[System.Obsolete][System.Serializable] public class C<T, U>(int v) : B(v), IFirstMarker where T : class, IFirstMarker where U : class, ISecondMarker { }↑
                """,
                """
                public class B(int value);

                public interface IFirstMarker { }
                public interface ISecondMarker { }

                [System.Obsolete]
                [System.Serializable]
                public class C<T, U>(int v) : B(v), IFirstMarker
                    where T : class, IFirstMarker
                    where U : class, ISecondMarker
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 30
    )]
    public Task Fix_identifier_width_projection_preserves_fitting_parameters_and_rebases_constraints() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                public class B(int x, int y);

                interface IFirstLongMarker { }

                ↓[System.Obsolete][System.Serializable] public partial class LongName<T>(int x, int y) : B(((((((((x)))))))), ((((((((x))))))))), IFirstLongMarker where T : class { }↑
                """,
                """
                public class B(int x, int y);

                interface IFirstLongMarker { }

                [System.Obsolete]
                [System.Serializable]
                public partial class
                    LongName<T>(int x, int y)
                        : B(
                            ((((((((x)))))))),
                            ((((((((x))))))))
                        ),
                            IFirstLongMarker
                        where T : class
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 27,
        Items = ItemCount.Single
    )]
    public Task Fix_section_indentation_before_width_preserves_fitting_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(27)
            .VerifyAsync(
                """
                ↓class C<T>
                            where T : class, new();↑
                """,
                """
                class C<T>
                    where T : class, new();
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above
    )]
    public Task Fix_attribute_separation_stops_threshold_before_body_and_constraint_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                public class B(int value);

                ↓[System.Obsolete][System.Serializable] public class C<T>(int v) : B(v) where T : class { }↑
                """,
                """
                public class B(int value);

                [System.Obsolete]
                [System.Serializable]
                public class C<T>(int v) : B(v) where T : class { }
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 30
    )]
    public Task No_diagnostic_for_compact_body_at_exact_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C<T> where T : class { }
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 28
    )]
    public Task Fix_identifier_width_preserves_attached_lists_and_rebases_base_and_constraints() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                interface IMarker { }

                ↓public partial class LongName<T>() : IMarker where T : class;↑
                """,
                """
                interface IMarker { }

                public partial class
                    LongName<T>()
                        : IMarker
                        where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 30,
        Items = ItemCount.Multiple
    )]
    public Task Fix_type_parameters_are_last_after_identifier_movement_and_empty_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓public partial class C<TFirstParameter, TSecondParameter>();↑
                """,
                """
                public partial class
                    C<
                        TFirstParameter,
                        TSecondParameter
                    >();
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 30,
        Items = ItemCount.Multiple
    )]
    public Task Fix_primary_parameters_stop_width_before_identifier_and_type_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                public class B(int x, int y);

                interface IFirstLongMarker { }

                ↓[System.Obsolete][System.Serializable] public partial class C<T>(int x, int y) : B(((((((((x)))))))), ((((((((x))))))))), IFirstLongMarker where T : class { }↑
                """,
                """
                public class B(int x, int y);

                interface IFirstLongMarker { }

                [System.Obsolete]
                [System.Serializable]
                public partial class C<T>(
                    int x,
                    int y
                )
                    : B(
                        ((((((((x)))))))),
                        ((((((((x))))))))
                    ),
                        IFirstLongMarker
                    where T : class
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 59,
        Items = ItemCount.Multiple
    )]
    public Task Fix_only_overlong_clause_expands_before_base_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(59)
            .VerifyAsync(
                """
                public class B(int value);

                interface IMarker { }

                ↓[System.Obsolete][System.Serializable] public class C<T, U>(int v) : B(v), IMarker where T : class, new() where U : class, System.Collections.Generic.IEnumerable<T>, new() { }↑
                """,
                """
                public class B(int value);

                interface IMarker { }

                [System.Obsolete]
                [System.Serializable]
                public class C<T, U>(int v) : B(v), IMarker
                    where T : class, new()
                    where U
                        : class,
                            System.Collections.Generic.IEnumerable<T>,
                            new()
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 24
    )]
    public Task Fix_separated_identifier_lets_keyword_move_and_stops_when_line_fits() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                ↓public abstract partial class
                    ExceptionallyLongUnbreakableClassName;↑
                """,
                """
                public abstract partial
                    class
                    ExceptionallyLongUnbreakableClassName;
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 10
    )]
    public Task Fix_keyword_and_every_modifier_after_the_first_move_right_to_left() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(10)
            .VerifyAsync(
                """
                ↓public abstract partial class C;↑
                """,
                """
                public
                    abstract
                    partial
                    class
                    C;
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 30,
        Trivia = TriviaKind.LineComment
    )]
    public Task No_diagnostic_for_overlong_body_and_detached_comments() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C<T>
                {
                    // An unbreakable body comment must not expand the class header.
                }
                // A detached trailing comment must not expand the class header either.
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 36,
        Items = ItemCount.Multiple
    )]
    public Task Fix_base_placement_suffices_after_constraint_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                public class B(int value);

                interface IMarker { }

                ↓[System.Obsolete][System.Serializable] public partial class C<T>(int value) : B(value), IMarker where T : class { }↑
                """,
                """
                public class B(int value);

                interface IMarker { }

                [System.Obsolete]
                [System.Serializable]
                public partial class C<T>(int value)
                    : B(value), IMarker
                    where T : class
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Multiple
    )]
    public Task Fix_attribute_separation_stops_threshold_before_body_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.Serializable] public class C<T>(int value) where T : class { }↑
                """,
                """
                [System.Obsolete]
                [System.Serializable]
                public class C<T>(int value) where T : class { }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 38,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_attribute_exterior_width_includes_trailing_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                ↓[System.Serializable] class C { }↑ // 😀
                """,
                """
                [System.Serializable]
                class C { } // 😀
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        MaxLineLength = 28
    )]
    public Task No_diagnostic_one_column_below_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                class C<T> where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 27
    )]
    public Task No_diagnostic_at_exact_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(27)
            .VerifyAsync(
                """
                class C<T> where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 26
    )]
    public Task Fix_section_one_column_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(26)
            .VerifyAsync(
                """
                ↓class C<T> where T : class;↑
                """,
                """
                class C<T>
                    where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 27,
        Items = ItemCount.Multiple
    )]
    public Task Fix_whole_section_width_preserves_fitting_clause_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(27)
            .VerifyAsync(
                """
                ↓class C<T, U> where T : class, new() where U : class, new();↑
                """,
                """
                class C<T, U>
                    where T : class, new()
                    where U : class, new();
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 16
    )]
    public Task Fix_authored_prefix_break_still_moves_overlong_modifier_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                ↓public abstract partial
                    class C;↑
                """,
                """
                public abstract
                    partial
                    class C;
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Empty,
        ExplicitUniqueAttribute = "Width applies after the empty-interior join"
    )]
    public Task Fix_overlong_line_after_empty_primary_parameter_join_applies_width_steps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓[System.Obsolete] class D<T>(
                ) : System.Object where T : class { }↑
                """,
                """
                [System.Obsolete]
                class D<T>() : System.Object
                    where T : class
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 30,
        ExplicitUniqueAttribute = "Primary parameter opener join precedes width"
    )]
    public Task Fix_overlong_line_after_primary_parameter_opener_join_chops_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓class LongClassName
                    (int first, int second);↑
                """,
                """
                class LongClassName(
                    int first,
                    int second
                );
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 20,
        IndentSize = 8
    )]
    public Task No_diagnostic_for_overwidth_name_after_keyword_no_wider_than_indentation() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .WithIndentSize(8)
            .VerifyAsync(
                """
                class VeryLongClassName
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 36,
        Items = ItemCount.Multiple
    )]
    public Task Fix_joinable_entry_break_measures_base_placement_as_joined() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                class C
                {
                    ↓class D : Base
                        <int>, System.IDisposable
                    {
                        public void Dispose() { }
                    }↑

                    class Base<T> { }
                }
                """,
                """
                class C
                {
                    class D
                        : Base<int>,
                            System.IDisposable
                    {
                        public void Dispose() { }
                    }

                    class Base<T> { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            Items = ItemCount.Single
        )
    ]
    public Task No_diagnostic_when_declaration_exceeds_50_but_base_list_does_not() =>
        StructuralHonestyAnalyzer.CreateTest()
            .VerifyAsync(
                """
                class CodeFixProvider { }

                internal sealed class CharsetFixProvider : CodeFixProvider
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_base_list_placement_when_base_list_itself_exceeds_50() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class VeryLongBaseClassNameThatExceedsFiftyCharactersOnItsOwn;

                ↓class C : VeryLongBaseClassNameThatExceedsFiftyCharactersOnItsOwn
                { }↑
                """,
                """
                class VeryLongBaseClassNameThatExceedsFiftyCharactersOnItsOwn;

                class C
                    : VeryLongBaseClassNameThatExceedsFiftyCharactersOnItsOwn
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            Items = ItemCount.Single
        )
    ]
    public Task No_diagnostic_when_declaration_exceeds_50_but_constraint_and_empty_body_fit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .VerifyAsync(
                """
                public sealed class SomeLongGenericClassName<T> where T : class { }
                """
            );
}
