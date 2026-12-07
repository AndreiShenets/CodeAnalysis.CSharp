using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FunctionPointerParameterList;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(FunctionPointerParameterListSyntax),
            typeof(FunctionPointerTypeSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_long_compact_list_below_maximum_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate*<System.Collections.Generic.List<int>, System.Threading.CancellationToken, void> callback;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FunctionPointerParameterListSyntax),
            typeof(FunctionPointerTypeSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 47,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_list_line_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithAllowUnsafe()
            .WithMaxLineLength(47)
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate*<int, long, string, decimal, void>
                        callback;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FunctionPointerParameterListSyntax),
            typeof(FunctionPointerTypeSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 46,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_list_line_one_above_width_limit_chops_after_declaration_steps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .WithMaxLineLength(46)
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate*↓<int, long, string, decimal, void>↑
                        callback;
                }
                """,
                """
                unsafe class C
                {
                    delegate*<
                        int,
                        long,
                        string,
                        decimal,
                        void
                    >
                        callback;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FunctionPointerParameterListSyntax),
            typeof(FunctionPointerTypeSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_joined_calling_convention_list_chops_overwidth_signature_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    ↓delegate* unmanaged
                        [Cdecl]<int, void> ptr↑;
                }
                """,
                """
                unsafe class C
                {
                    delegate* unmanaged[Cdecl]<
                        int,
                        void
                    >
                        ptr;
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
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_chopped_calling_convention_list_places_signature_at_type_baseline_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    ↓delegate* unmanaged[Cdecl

                        , SuppressGCTransition]<int, void> callback↑;
                }
                """,
                """
                unsafe class C
                {
                    delegate* unmanaged[
                        Cdecl,
                        SuppressGCTransition
                    ]<
                        int,
                        void
                    >
                        callback;
                }
                """
            );
}
