using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FunctionPointerType;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(FunctionPointerTypeSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_guarded_convention_continues_an_already_continued_return_type() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    ↓public
                        delegate* // keep
                    managed<int, void> M() => null;↑
                }
                """,
                """
                unsafe class C
                {
                    public
                        delegate* // keep
                            managed<int, void>
                        M()
                            => null;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FunctionPointerTypeSyntax),
            typeof(ParameterSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_parameter_type_joins_and_keeps_the_parameter_list_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    void M(↓delegate*
                        <int, void>↑ callback)
                    {
                    }
                }
                """,
                """
                unsafe class C
                {
                    void M(delegate*<int, void> callback)
                    {
                    }
                }
                """
            );
}
