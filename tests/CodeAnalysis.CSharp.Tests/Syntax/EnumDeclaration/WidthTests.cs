using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.EnumDeclaration;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(EnumDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_three_members_at_fifty_characters() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            enum ExactlyFiftyCharactersLongNameABC { A, B, C }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EnumDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_four_members_or_fifty_one_characters_chop_even_below_maximum_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓enum E { A, B, C, D }↑
                ↓enum ExactlyFiftyCharactersLongNameABCD { A, B, C }↑
                """,
                """
                enum E
                {
                    A,
                    B,
                    C,
                    D
                }

                enum ExactlyFiftyCharactersLongNameABCD
                {
                    A,
                    B,
                    C
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(EnumDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Below,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task Fix_internal_comment_and_optional_semicolon_count_toward_local_threshold() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓enum E /*012345678901234567890123456*/ { A, B, C };↑
                """,
                """
                enum E /*012345678901234567890123456*/
                {
                    A,
                    B,
                    C
                };
                """
            );

    [Test]
    [
        TestArea(
            typeof(EnumDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Below,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_same_line_attribute_separation_precedes_local_threshold() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[System.Flags] public enum LongNameEnum { A, B, C }↑ // choices
                """,
                """
                [System.Flags]
                public enum LongNameEnum { A, B, C } // choices
                """
            );

    [Test]
    [
        TestArea(
            typeof(EnumDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_trailing_comment_outside_local_measurement() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [System.Flags] public enum E { A, B, C } // Available choices
            """
        );

    [Test]
    [
        TestArea(
            typeof(EnumDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_indentation_outside_local_measurement() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                enum ExactlyFiftyCharactersLongNameABC { A, B, C }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EnumDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            Items = ItemCount.Multiple,
            MaxLineLength = 15
        )
    ]
    public Task No_diagnostic_for_single_line_enum_at_maximum_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(15)
            .VerifyAsync(
                """
                enum E { A, B }
                """
            );

    [Test]
    [
        TestArea(
            typeof(EnumDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 14
        )
    ]
    public Task Fix_maximum_width_chops_even_when_count_and_local_length_are_small() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(14)
            .VerifyAsync(
                """
                ↓enum E { A, B }↑
                """,
                """
                enum E
                {
                    A,
                    B
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(EnumDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 20
        )
    ]
    public Task Fix_underlying_type_width_after_body_stops_before_identifier_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                ↓public enum LongName : byte { A }↑
                """,
                """
                public enum LongName
                    : byte
                {
                    A
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(EnumDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 15
        )
    ]
    public Task Fix_identifier_width_after_body_and_underlying_type_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(15)
            .VerifyAsync(
                """
                ↓public enum LongName : byte { A }↑
                """,
                """
                public enum
                    LongName
                        : byte
                {
                    A
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(EnumDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 20,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_exhausted_member_and_trailing_comment_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                enum E
                {
                    UnavoidablyLongMemberName =
                        1
                } // Unavoidably long trailing comment
                """
            );

    [Test]
    [
        TestArea(
            typeof(EnumDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 40,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_trailing_comment_counts_toward_maximum_line_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓enum E { A, B }↑ // Available choices for callers
                """,
                """
                enum E
                {
                    A,
                    B
                } // Available choices for callers
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(EnumDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 30
        )
    ]
    public Task Fix_attribute_exterior_width_stops_before_compact_body_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓[System.Flags] public enum E { A, B, C }↑
                """,
                """
                [System.Flags]
                public enum E { A, B, C }
                """
            );

    [Test]
    [
        TestArea(
            typeof(EnumDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 14
        )
    ]
    public Task Fix_keyword_and_every_modifier_after_the_first_move_right_to_left() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(14)
            .VerifyAsync(
                """
                class C
                {
                    ↓protected internal enum LongEnumName { A }↑
                }
                """,
                """
                class C
                {
                    protected
                        internal
                        enum
                        LongEnumName
                    {
                        A
                    }
                }
                """
            );
}
