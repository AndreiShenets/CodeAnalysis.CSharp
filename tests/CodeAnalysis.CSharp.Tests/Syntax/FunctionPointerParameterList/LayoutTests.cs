using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FunctionPointerParameterList;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(FunctionPointerParameterListSyntax),
            typeof(FunctionPointerTypeSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_and_canonical_multiline_lists() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate*<int, long, void> compact;

                    delegate*<
                        int,
                        long,
                        void
                    > chopped;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FunctionPointerParameterListSyntax),
            typeof(FunctionPointerTypeSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_multiline_list_chops_entries_joins_commas_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate*↓<int

                        , long,
                        void>↑ callback;
                }
                """,
                """
                unsafe class C
                {
                    delegate*<
                        int,
                        long,
                        void
                    > callback;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FunctionPointerParameterListSyntax),
            typeof(FunctionPointerTypeSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment | TriviaKind.BlockComment
        )
    ]
    public Task Fix_owned_comment_boundaries_keep_opener_comment_guarded_comma_and_closer_comment_at_entry_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate*↓</* opener */
                int // first
                        , void
                    // last
                        >↑ callback;
                }
                """,
                """
                unsafe class C
                {
                    delegate*</* opener */
                        int // first
                        ,
                        void
                        // last
                    > callback;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FunctionPointerParameterListSyntax),
            typeof(FunctionPointerTypeSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_entry_chops_list_and_moves_only_the_entry_start() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate*↓<System.Tuple<
                        int
                    >, void>↑ callback;
                }
                """,
                """
                unsafe class C
                {
                    delegate*<
                        System.Tuple<
                            int
                        >,
                        void
                    > callback;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FunctionPointerParameterListSyntax),
            typeof(FunctionPointerTypeSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_list_baselines_follow_guarded_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate* // keep
                        ↓<int,
                    void>↑ callback;
                }
                """,
                """
                unsafe class C
                {
                    delegate* // keep
                        <
                            int,
                            void
                        > callback;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FunctionPointerParameterListSyntax),
            typeof(FunctionPointerTypeSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_at_list_delimiters_and_comma() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate*↓<int,void>↑ pointer;
                }
                """,
                """
                unsafe class C
                {
                    delegate*<int, void> pointer;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FunctionPointerParameterListSyntax),
            typeof(FunctionPointerTypeSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_list_delimiters_and_comma() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate*↓<  	 int  ,  void  >↑ pointer;
                }
                """,
                """
                unsafe class C
                {
                    delegate*<int, void> pointer;
                }
                """
            );
}
