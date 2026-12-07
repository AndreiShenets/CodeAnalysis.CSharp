using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FunctionPointerCallingConvention;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(FunctionPointerCallingConventionSyntax),
            typeof(FunctionPointerTypeSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_attached_and_guarded_convention_lists() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate* unmanaged[Cdecl]<int, void> attached;

                    delegate* unmanaged // keep
                        [Cdecl]<int, void> guarded;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FunctionPointerCallingConventionSyntax),
            typeof(FunctionPointerTypeSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_break_joins_and_guarded_list_uses_baseline_plus_one_without_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate* ↓unmanaged
                        [Cdecl]↑<int, void> joined;

                    delegate* ↓unmanaged // keep

                    [Cdecl]↑<int, void> guarded;
                }
                """,
                """
                unsafe class C
                {
                    delegate* unmanaged[Cdecl]<int, void> joined;

                    delegate* unmanaged // keep
                        [Cdecl]<int, void> guarded;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FunctionPointerCallingConventionSyntax),
            typeof(FunctionPointerTypeSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_at_unmanaged_list_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate* ↓unmanaged  	 [Cdecl]↑<void> pointer;
                }
                """,
                """
                unsafe class C
                {
                    delegate* unmanaged[Cdecl]<void> pointer;
                }
                """
            );
}
