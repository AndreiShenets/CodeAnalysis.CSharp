using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.EnumDeclaration;

public class LayoutTests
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
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty
        )
    ]
    public Task No_diagnostic_for_compact_empty_enum_and_optional_semicolon() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            enum E { }
            enum F { };
            """
        );

    [Test]
    [
        TestArea(
            typeof(EnumDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_authored_multiline_body_chops_without_collapsing_or_adding_trailing_comma() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓enum E
                {
                A, B
                }↑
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
            typeof(EnumDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_short_chopped_enum_with_trailing_comma() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            enum E
            {
                A,
                B,
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EnumDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_header_continuations_body_and_standalone_semicolon_use_structural_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓public

                enum

                E { A }

                    ;↑
                """,
                """
                public
                    enum
                    E
                {
                    A
                }
                ;
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(EnumDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_continued_header_places_underlying_type_below_name_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓enum
                E : byte { A }↑
                """,
                """
                enum
                    E
                        : byte
                {
                    A
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(EnumDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_trailing_underlying_type_colon_preserves_separation_and_removes_body_gap() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓enum E :
                    byte

                { A }↑
                """,
                """
                enum E :
                    byte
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
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Gaps = Gap.MultipleBlankLines,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_empty_multiline_body_places_braces_and_body_comment_at_owned_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓enum E


                    {

                // body

                    }↑
                """,
                """
                enum E
                {
                    // body
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(EnumMemberDeclarationSyntax),
            typeof(EnumDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.MultipleBlankLines,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_list_gaps_and_comma_join_preserve_multiline_value_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓enum E
                {

                A =
                        1

                    ,


                B = 2,

                // closer

                }↑
                """,
                """
                enum E
                {
                    A =
                        1,
                    B = 2,
                    // closer
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(EnumDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_at_header_braces_and_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            ↓public enum E: byte{X,Y,}↑

            ↓[A]enum F{}↑
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            public enum E : byte { X, Y, }

            [A] enum F { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EnumDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_header_braces_and_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            ↓public  enum  E  : byte  {  A  ,  B  ,  }  ;↑

            ↓[A] 	[B(false)]  enum F {  }↑
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            public enum E : byte { A, B, };

            [A][B(false)] enum F { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EnumDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_joinable_base_type_and_member_value_breaks_keep_compact_enums_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                enum E : ↓System
                    .Byte↑ { A }

                enum F { A = ↓-
                    1↑, B }
                """,
                """
                enum E : System.Byte { A }

                enum F { A = -1, B }
                """
            );
}
