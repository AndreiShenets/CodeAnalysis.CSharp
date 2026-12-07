using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FieldDeclaration;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(FieldDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_inline_boundaries_and_compact_attributes() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System;

            class C
            {
                [Obsolete] public static int First = 1;
                public int Third;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(FieldDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_modifier_and_declaration_continuations_and_standalone_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓public

                  static
                              readonly

              int Value

                        ;↑
            }
            """,
            """
            class C
            {
                public
                    static
                    readonly
                    int Value
                ;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(VariableDeclarationSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task Fix_declaration_start_after_modifier_comment_without_editing_child_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓public /* modifier
              exact */ int Value;↑
            }
            """,
            """
            class C
            {
                public /* modifier
              exact */
                    int Value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(FieldDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task Fix_terminator_comment_uses_field_baseline_and_separates_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓[System.Obsolete] public int Value
                        /* terminator */ ;↑
            }
            """,
            """
            class C
            {
                [System.Obsolete]
                public int Value
                /* terminator */
                ;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(FieldDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_at_attributes_modifiers_declaration_and_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;

            class C
            {
                ↓[Obsolete]public static int Value = 1;↑
            }
            """,
            """
            using System;

            class C
            {
                [Obsolete] public static int Value = 1;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(FieldDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_at_attributes_modifiers_declaration_and_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;

            class C
            {
                ↓[Obsolete]  	 public  static  int Value = 1  ;↑

                public
                    ↓int  Other =
                        1↑;
            }
            """,
            """
            using System;

            class C
            {
                [Obsolete] public static int Value = 1;

                public
                    int Other =
                        1;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(FieldDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_type_break_keeps_attribute_on_the_field_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    [System.Obsolete] ↓int
                        []↑ f = [];
                }
                """,
                """
                class C
                {
                    [System.Obsolete] int[] f = [];
                }
                """
            );
}
