#pragma warning disable RSEXPERIMENTAL006 // UnsafeExpressionSyntax is a preview Roslyn API.

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.UnsafeExpression;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(UnsafeExpressionSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_unsafe_expressions_in_field_argument_assignment_and_catch_filter_hosts() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithLanguageVersion(LanguageVersion.Preview)
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    static int* p;
                    static readonly int Signature = unsafe (*p);

                    void M(int value)
                    {
                        M(unsafe (*p));
                        unsafe (*p) = value;

                        try
                        {
                            M(value);
                        }
                        catch when (unsafe (*p) > 0)
                        {
                        }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnsafeExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_equals_value_moves_predicted_multiline_unsafe_expression_below_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithLanguageVersion(LanguageVersion.Preview)
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    bool* a;
                    bool* b;
                    bool* c;
                    bool* d;

                    void M()
                    {
                        var ok ↓= unsafe (*a || *b || *c || *d)↑;
                    }
                }
                """,
                """
                class C
                {
                    bool* a;
                    bool* b;
                    bool* c;
                    bool* d;

                    void M()
                    {
                        var ok =
                            unsafe (
                                *a
                                || *b
                                || *c
                                || *d
                            );
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnsafeExpressionSyntax),
            typeof(BinaryExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_right_operand_after_leading_operator_uses_operator_level_as_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithLanguageVersion(LanguageVersion.Preview)
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    bool* a;
                    bool* b;
                    bool* c;
                    bool* d;

                    void M(bool isE)
                    {
                        var ok =
                            isE
                            && ↓unsafe (*a || *b || *c || *d)↑;
                    }
                }
                """,
                """
                class C
                {
                    bool* a;
                    bool* b;
                    bool* c;
                    bool* d;

                    void M(bool isE)
                    {
                        var ok =
                            isE
                            && unsafe (
                                *a
                                || *b
                                || *c
                                || *d
                            );
                    }
                }
                """
            );
}
