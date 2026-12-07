using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.VariableDeclaration;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(VariableDeclarationSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 30
        )
    ]
    public Task No_diagnostic_for_declaration_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    System.Int32 VeryLongName;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(VariableDeclarationSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 30
        )
    ]
    public Task Fix_leading_declaration_moves_name_one_above_width_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓System.Int32 VeryLongNameX↑;
                }
                """,
                """
                class C
                {
                    System.Int32
                        VeryLongNameX;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(VariableDeclarationSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 30,
            ExplicitUniqueAttribute = "Type width must exceed indent size"
        )
    ]
    public Task Fix_name_moves_only_when_type_is_wider_than_indent_size() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    long VeryLongFieldNameAbcd;

                    ↓short VeryLongFieldNameAbc↑;
                }
                """,
                """
                class C
                {
                    long VeryLongFieldNameAbcd;

                    short
                        VeryLongFieldNameAbc;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(VariableDeclarationSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 30,
            ExplicitUniqueAttribute = "Initializer split suffices"
        )
    ]
    public Task Fix_initializer_split_precedes_name_move() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    System.Int32 MemberName ↓= 1↑;
                }
                """,
                """
                class C
                {
                    System.Int32 MemberName =
                        1;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(VariableDeclarationSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 30,
            ExplicitUniqueAttribute = "Initializer split is insufficient"
        )
    ]
    public Task Fix_name_moves_with_initializer_when_initializer_split_is_insufficient() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓System.Int32 SixteenCharsName = 1↑;
                }
                """,
                """
                class C
                {
                    System.Int32
                        SixteenCharsName = 1;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(VariableDeclarationSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 30
        )
    ]
    public Task Fix_all_chopped_declarators_move_when_first_line_still_exceeds_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓System.Int32 VeryLongFirstNameX, Second↑;
                }
                """,
                """
                class C
                {
                    System.Int32
                        VeryLongFirstNameX,
                        Second;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(VariableDeclarationSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 30,
            ExplicitUniqueAttribute = "Whole declaration moves before its name"
        )
    ]
    public Task Fix_whole_declaration_moves_first_then_name_at_same_host_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static System.Int32 VeryLongFieldName;↑
                }
                """,
                """
                class C
                {
                    public static
                        System.Int32
                        VeryLongFieldName;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(VariableDeclarationSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 30,
            ExplicitUniqueAttribute = "Whole declaration, name, then initializer value move"
        )
    ]
    public Task Fix_declaration_name_and_value_move_in_turn_with_flat_name_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static System.String VeryLongFieldName = "something long that moves to next line";↑
                }
                """,
                """
                class C
                {
                    public static
                        System.String
                        VeryLongFieldName =
                            "something long that moves to next line";
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(VariableDeclarationSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 32,
            ExplicitUniqueAttribute = "Declarator chop suffices for the host header"
        )
    ]
    public Task Fix_host_header_stays_when_declarator_chop_fits_exactly() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                class C
                {
                    public static ↓int First = 1, Second = 2↑;
                }
                """,
                """
                class C
                {
                    public static int First = 1,
                        Second = 2;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(VariableDeclarationSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 30,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_guarded_comma_does_not_let_host_header_wait() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static System.Int32 VeryLongName // guard
                        ,
                        Second;↑
                }
                """,
                """
                class C
                {
                    public static
                        System.Int32
                        VeryLongName // guard
                        ,
                        Second;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(VariableDeclarationSyntax),
            typeof(LocalDeclarationStatementSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 24
        )
    ]
    public Task Fix_joinable_lone_equals_moves_declarator_and_places_value_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓string formatted
                        =
                            "Value"↑;
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        string
                            formatted =
                                "Value";
                    }
                }
                """
            );
}
