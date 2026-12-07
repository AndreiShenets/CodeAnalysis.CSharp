using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PointerType;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(PointerTypeSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_guarded_asterisk_continues_an_already_continued_return_type() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    ↓public
                        int // result type
                * M()
                    {
                        return null;
                    }↑
                }
                """,
                """
                unsafe class C
                {
                    public
                        int // result type
                            *
                        M()
                    {
                        return null;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(PointerTypeSyntax),
            typeof(ParameterSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_parameter_type_asterisk_joins_and_keeps_the_parameter_list_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    void M(↓int
                        *↑ values)
                    {
                    }
                }
                """,
                """
                unsafe class C
                {
                    void M(int* values)
                    {
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(PointerTypeSyntax),
            typeof(CastExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_cast_type_asterisk_joins_through_otherwise_unformatted_cast() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    void* M(nint address)
                    {
                        return (↓void
                            *↑)address;
                    }
                }
                """,
                """
                unsafe class C
                {
                    void* M(nint address)
                    {
                        return (void*)address;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(PointerTypeSyntax),
            typeof(FunctionPointerParameterSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_function_pointer_parameter_asterisks_join_or_continue_the_entry_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate*<
                        ↓int
                            *↑,
                        ↓long // keep
                *↑,
                        void
                    > callback;
                }
                """,
                """
                unsafe class C
                {
                    delegate*<
                        int*,
                        long // keep
                            *,
                        void
                    > callback;
                }
                """
            );
}
