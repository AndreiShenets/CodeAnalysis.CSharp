using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TypeParameterConstraintClause;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task No_diagnostic_for_clause_at_syntax_width_50_with_comments() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface IA { }

            class C<T>
                where /* names */ T : /* first */ class, IA, new()
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task Fix_clause_at_syntax_width_51_with_comments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            interface IA { }

            class C<T>
                ↓where /* names */ T : /* second */ class, IA, new()↑
            { }
            """,
            """
            interface IA { }

            class C<T>
                where /* names */ T
                    : /* second */ class,
                        IA,
                        new()
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            Items = ItemCount.Multiple,
            MaxLineLength = 26
        )
    ]
    public Task No_diagnostic_for_clause_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(26)
            .VerifyAsync(
                """
                class C<T>
                    where T : class, new()
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 25
        )
    ]
    public Task Fix_clause_one_above_width_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C<T>
                    ↓where T : class, new()↑
                { }
                """,
                """
                class C<T>
                    where T
                        : class,
                            new()
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 30,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task Fix_full_line_suffix_pressure_preserves_parent_owned_trailing_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C<T>
                    ↓where T : class↑ /* suffix */
                { }
                """,
                """
                class C<T>
                    where T
                        : class /* suffix */
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.At,
            Items = ItemCount.Multiple,
            MaxLineLength = 26
        )
    ]
    public Task Fix_excess_whitespace_is_removed_before_width_so_clause_fits() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(26)
            .VerifyAsync(
                """
                class C<T>
                    ↓where T : class,  new()↑
                { }
                """,
                """
                class C<T>
                    where T : class, new()
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 25,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_exhausted_width_inside_an_opaque_constraint() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C<T>
                    where T
                        : System.Collections // namespace
                            .IEnumerable
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 40
        )
    ]
    public Task Fix_section_placement_removes_prefix_pressure_before_clause_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓class C<T>
                    : System.IDisposable where T : class, new()
                {
                    public void Dispose() { }
                }↑
                """,
                """
                class C<T>
                    : System.IDisposable
                    where T : class, new()
                {
                    public void Dispose() { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 26
        )
    ]
    public Task Fix_spacing_fix_keeps_trailing_semicolon_in_constraint_width_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(26)
            .VerifyAsync(
                """
                delegate void D<T>()
                    ↓where  T : class, new()↑;
                """,
                """
                delegate void D<T>()
                    where T
                        : class,
                            new();
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 40
        )
    ]
    public Task Fix_joinable_constraint_type_break_moves_clause_like_single_line_input() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓void N<T>() where T : Base
                        <int>, new() { }↑

                    class Base<T> { }
                }
                """,
                """
                class C
                {
                    void N<T>()
                        where T : Base<int>, new()
                    { }

                    class Base<T> { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30
        )
    ]
    public Task Fix_joinable_type_argument_break_in_moving_clause_keeps_type_arguments_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓void N<T>() where T : Base
                        <int>, new() { }↑

                    class Base<T> { }
                }
                """,
                """
                class C
                {
                    void N<T>()
                        where T
                            : Base<int>,
                                new()
                    { }

                    class Base<T> { }
                }
                """
            );
}
