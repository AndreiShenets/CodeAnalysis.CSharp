using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.VariableDeclaration;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(VariableDeclarationSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_inline_and_separated_names_and_chopped_declarators() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int Value = 1;

                System.Int32
                    Other;

                int First = 1,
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
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_separated_name_uses_continuation_without_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓int


                        Value↑;
            }
            """,
            """
            class C
            {
                int
                    Value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(VariableDeclarationSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.EntryCount,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_inline_declarators_always_chop_after_the_first() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓int First = 1, Second = 2, Third = 3↑;
            }
            """,
            """
            class C
            {
                int First = 1,
                    Second = 2,
                    Third = 3;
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
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_leading_commas_join_previous_declarator_and_entries_rebase() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓int First

                        , Second
              , Third↑;
            }
            """,
            """
            class C
            {
                int First,
                    Second,
                    Third;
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
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_guarded_comma_stays_separate_at_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓int First // first
                , Second↑;
            }
            """,
            """
            class C
            {
                int First // first
                    ,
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
            Trigger.EntryCount,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            ExplicitUniqueAttribute = "Declaration starts on the host continuation line"
        )
    ]
    public Task Fix_declarators_share_host_continuation_with_separated_declaration() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public
                    ↓int First, Second↑;
            }
            """,
            """
            class C
            {
                public
                    int First,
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
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_before_first_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓int[]first,
                    second↑;
            }
            """,
            """
            class C
            {
                int[] first,
                    second;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(VariableDeclarationSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_before_first_name_and_comma() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓int[]	 first  ,
                    second↑;
            }
            """,
            """
            class C
            {
                int[] first,
                    second;
            }
            """
        );
}
