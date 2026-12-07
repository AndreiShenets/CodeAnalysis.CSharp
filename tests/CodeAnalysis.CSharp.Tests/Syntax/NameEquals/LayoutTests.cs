using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.NameEquals;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(NameEqualsSyntax),
            typeof(UsingDirectiveSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment | TriviaKind.BlockComment
        )
    ]
    public Task No_diagnostic_for_inline_and_authored_leading_equals_with_inline_targets() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            global using Global = System.String;
            using @class  /* name */  = string;
            using Leading
                = System.Int32;
            using Guarded // name
                = System.Boolean;
            using
                Continued
                    = System.Char;
            """
        );

    [Test]
    [
        TestArea(
            typeof(NameEqualsSyntax),
            typeof(UsingDirectiveSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_authored_leading_equals_removes_gaps_and_uses_each_alias_structural_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using ↓Text


                        =↑ System.String;
            using
                ↓Number


                            =↑ System.Int32;
            """,
            """
            using Text
                = System.String;
            using
                Number
                    = System.Int32;
            """
        );

    [Test]
    [
        TestArea(
            typeof(NameEqualsSyntax),
            typeof(UsingDirectiveSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_lone_equals_joins_name_without_moving_the_separated_target() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using ↓Text

                        =↑
                System.String;
            """,
            """
            using Text =
                System.String;
            """
        );

    [Test]
    [
        TestArea(
            typeof(UsingDirectiveSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment | TriviaKind.BlockComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_guarded_equals_and_comments_then_indents_the_target_one_level_further() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓using Text // name

                        /* keep */
                        = // target
                System.String;↑
            """,
            """
            using Text // name
                /* keep */
                = // target
                    System.String;
            """
        );

    [Test]
    [
        TestArea(
            typeof(NameEqualsSyntax),
            typeof(UsingDirectiveSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_lone_equals_joins_name_while_keeping_its_trailing_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using ↓Text
                    =↑ // target
                System.String;
            """,
            """
            using Text = // target
                System.String;
            """
        );

    [Test]
    [
        TestArea(
            typeof(NameEqualsSyntax),
            typeof(UsingDirectiveSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_missing_whitespace_before_alias_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using ↓Text=↑ System.String;
            """,
            """
            using Text = System.String;
            """
        );

    [Test]
    [
        TestArea(
            typeof(NameEqualsSyntax),
            typeof(UsingDirectiveSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_before_alias_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using ↓Text	  =↑ System.String;
            """,
            """
            using Text = System.String;
            """
        );
}
