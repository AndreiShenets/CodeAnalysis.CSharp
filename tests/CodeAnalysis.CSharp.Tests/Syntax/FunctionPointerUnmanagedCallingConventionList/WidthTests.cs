using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FunctionPointerUnmanagedCallingConventionList;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(FunctionPointerUnmanagedCallingConventionListSyntax),
        typeof(FunctionPointerCallingConventionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_overlong_list_without_owned_width_reduction() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithAllowUnsafe()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate* unmanaged[Cdecl, SuppressGCTransition]<
                        int,
                        void
                    >
                        callback;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(FunctionPointerUnmanagedCallingConventionListSyntax),
        typeof(FunctionPointerTypeSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Multiple
    )]
    public Task Fix_overwidth_after_signature_chop_chops_calling_convention_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    ↓delegate* unmanaged[Cdecl, SuppressGCTransition]<int, void> callback↑;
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
                    > callback;
                }
                """
            );
}
