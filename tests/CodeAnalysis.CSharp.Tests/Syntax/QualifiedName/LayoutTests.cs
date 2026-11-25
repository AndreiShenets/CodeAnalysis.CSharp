using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.QualifiedName;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(QualifiedNameSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant
    )]
    public Task No_diagnostic_for_attached_dots_in_simple_and_nested_names() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                System.Int32 attached;
                System.Collections.Generic.Dictionary<int, string>.KeyCollection nested;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(QualifiedNameSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_whitespace_only_dot_boundaries_join_without_separator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓System
                    .Int32↑ beforeDot;

                ↓System.

                    Int32↑ afterDot;

                ↓System.Collections.Generic.Dictionary<int, string>
                    .KeyCollection↑ genericLeft;
            }
            """,
            """
            class C
            {
                System.Int32 beforeDot;

                System.Int32 afterDot;

                System.Collections.Generic.Dictionary<int, string>.KeyCollection genericLeft;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(QualifiedNameSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_protected_boundaries_place_the_following_part_at_name_line_level_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓System // namespace
            .Int32↑ beforeDot;

                ↓System. // namespace

                            Int32↑ afterDot;
            }
            """,
            """
            class C
            {
                System // namespace
                    .Int32 beforeDot;

                System. // namespace
                    Int32 afterDot;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(QualifiedNameSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.MultilineComment
    )]
    public Task Fix_part_on_multiline_comment_final_line_separates_at_name_line_level_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓System /* namespace
                   exact interior */ .Int32↑ beforeDot;

                ↓System. /* namespace
                   exact interior */ Int32↑ afterDot;
            }
            """,
            """
            class C
            {
                System /* namespace
                   exact interior */
                    .Int32 beforeDot;

                System. /* namespace
                   exact interior */
                    Int32 afterDot;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(QualifiedNameSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_nested_protected_dots_share_one_continuation_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓System // root
                        .Collections // namespace
                .ArrayList↑ value;
            }
            """,
            """
            class C
            {
                System // root
                    .Collections // namespace
                    .ArrayList value;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(QualifiedNameSyntax),
        typeof(TypeArgumentListSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_protected_dot_of_nested_entry_continues_the_entry_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Collections.Generic.Dictionary<
                    int,
                    ↓System // nested
            .String↑
                > value;
            }
            """,
            """
            class C
            {
                System.Collections.Generic.Dictionary<
                    int,
                    System // nested
                        .String
                > value;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(QualifiedNameSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_excess_whitespace_around_dot() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓System 	.  Int32↑ value;
            }
            """,
            """
            class C
            {
                System.Int32 value;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(QualifiedNameSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "Joined dot moves the multiline type argument list"
    )]
    public Task Fix_joined_qualified_name_places_type_argument_list_at_declaration_level_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓System.Collections
                    .Generic↑.List<
                        int
                    > value;
            }
            """,
            """
            class C
            {
                System.Collections.Generic.List<
                    int
                > value;
            }
            """
        );
}
