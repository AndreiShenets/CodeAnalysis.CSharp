using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.EqualsValueClause;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(EqualsValueClauseSyntax),
            typeof(LocalDeclarationStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_local_variable_value_uses_statement_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    var value ↓=


              0↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    var value =
                        0;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EqualsValueClauseSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_property_initializer_after_accessor_list_keeps_property_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int P
                {
                    get;
                } ↓=

              1↑;
            }
            """,
            """
            class C
            {
                public int P
                {
                    get;
                } =
                    1;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EqualsValueClauseSyntax),
            typeof(ParameterSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_parameter_default_value_uses_parameter_baseline_and_keeps_list_comma() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            delegate void D(
                int first ↓=

            1↑,
                int second = 2
            );
            """,
            """
            delegate void D(
                int first =
                    1,
                int second = 2
            );
            """
        );

    [Test]
    [
        TestArea(
            typeof(EqualsValueClauseSyntax),
            typeof(EnumMemberDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_enum_member_value_uses_member_baseline_and_keeps_enum_comma() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            enum E
            {
                Value ↓=

            1↑,
            }
            """,
            """
            enum E
            {
                Value =
                    1,
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EqualsValueClauseSyntax),
            typeof(LocalDeclarationStatementSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_predicted_multiline_lambda_value_moves_below_equals_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Func<int> f ↓= () => { return 0; }↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Func<int> f =
                        () =>
                        {
                            return 0;
                        };
                }
            }
            """
        );
}
