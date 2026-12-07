using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.VariableDeclarator;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(VariableDeclaratorSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_inline_initializers_and_authored_leading_equals() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int Bare;
                int Inline = 1;
                int Compact = 0;

                int Leading
                    = 2;

                int Guarded // value
                    = 3;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(VariableDeclaratorSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_separated_initializer_uses_continuation_without_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int ↓Value


              = 1↑;
            }
            """,
            """
            class C
            {
                int Value
                    = 1;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(VariableDeclaratorSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_later_declarator_initializer_continues_from_its_own_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int First = 1,
                    ↓Second

                = 2↑;
            }
            """,
            """
            class C
            {
                int First = 1,
                    Second
                        = 2;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(VariableDeclaratorSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_initializer_start_preserves_multiline_value_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string ↓Text
                        = @"first
            exact second line"↑;
            }
            """,
            """
            class C
            {
                string Text
                    = @"first
            exact second line";
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(BracketedArgumentListSyntax),
            typeof(VariableDeclaratorSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_fixed_buffer_inline_and_guarded_bracket() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe struct S
                {
                    fixed int Buffer[4];

                    fixed int Guarded // size
                        [4];
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BracketedArgumentListSyntax),
            typeof(VariableDeclaratorSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_fixed_buffer_bracket_reattaches_unless_guarded_by_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe struct S
                {
                    fixed int ↓Buffer

                        [4]↑;

                    fixed int ↓Guarded // size
                [4]↑;
                }
                """,
                """
                unsafe struct S
                {
                    fixed int Buffer[4];

                    fixed int Guarded // size
                        [4];
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(VariableDeclaratorSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine,
            ExplicitUniqueAttribute = "Lone equals joins the name"
        )
    ]
    public Task Fix_lone_equals_joins_name_and_value_moves_to_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int ↓Value
                    =

              1↑;
            }
            """,
            """
            class C
            {
                int Value =
                    1;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(VariableDeclaratorSyntax),
            typeof(VariableDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_before_initializer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    int ↓value= 1↑;
                }

                unsafe struct S
                {
                    fixed int Buffer[4];
                }
                """,
                """
                class C
                {
                    int value = 1;
                }

                unsafe struct S
                {
                    fixed int Buffer[4];
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(VariableDeclaratorSyntax),
            typeof(VariableDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_before_initializer_and_fixed_buffer_bracket() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    int ↓value	 = 1↑;
                }

                unsafe struct S
                {
                    fixed int ↓Buffer  [4]↑;
                }
                """,
                """
                class C
                {
                    int value = 1;
                }

                unsafe struct S
                {
                    fixed int Buffer[4];
                }
                """
            );
}
