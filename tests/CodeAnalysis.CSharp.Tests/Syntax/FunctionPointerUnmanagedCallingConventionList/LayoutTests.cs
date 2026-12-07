using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FunctionPointerUnmanagedCallingConventionList;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(FunctionPointerUnmanagedCallingConventionListSyntax),
            typeof(FunctionPointerCallingConventionSyntax),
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
                    delegate* unmanaged[Cdecl, SuppressGCTransition]<int, void> compact;

                    delegate* unmanaged[
                        Cdecl,
                        SuppressGCTransition
                    ]<int, void> chopped;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FunctionPointerUnmanagedCallingConventionListSyntax),
            typeof(FunctionPointerCallingConventionSyntax),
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
                    delegate* unmanaged↓[Cdecl
                        , SuppressGCTransition,

                        MemberFunction]↑<int, void> callback;
                }
                """,
                """
                unsafe class C
                {
                    delegate* unmanaged[
                        Cdecl,
                        SuppressGCTransition,
                        MemberFunction
                    ]<int, void> callback;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FunctionPointerUnmanagedCallingConventionListSyntax),
            typeof(FunctionPointerCallingConventionSyntax),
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
                    delegate* unmanaged↓[Cdecl,SuppressGCTransition]↑<void> pointer;
                }
                """,
                """
                unsafe class C
                {
                    delegate* unmanaged[Cdecl, SuppressGCTransition]<void> pointer;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FunctionPointerUnmanagedCallingConventionListSyntax),
            typeof(FunctionPointerCallingConventionSyntax),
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
                    delegate* unmanaged↓[  	 Cdecl  ,  SuppressGCTransition  ]↑<void> pointer;
                }
                """,
                """
                unsafe class C
                {
                    delegate* unmanaged[Cdecl, SuppressGCTransition]<void> pointer;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FunctionPointerUnmanagedCallingConventionListSyntax),
            typeof(FunctionPointerCallingConventionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_chopped_conventions_after_guarded_delegate_use_the_opener_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate // c
                        * unmanaged↓[Cdecl,
                        SuppressGCTransition]↑<void> callback;
                }
                """,
                """
                unsafe class C
                {
                    delegate // c
                        * unmanaged[
                            Cdecl,
                            SuppressGCTransition
                        ]<void> callback;
                }
                """
            );
}
