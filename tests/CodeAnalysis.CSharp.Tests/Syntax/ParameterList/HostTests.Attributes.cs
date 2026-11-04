using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ParameterList;

public partial class HostTests
{
    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "Historical attribute expansion must recalculate containing-entry baselines in one fix"
    )]
    public Task Fix_attribute_expansion_rebaselines_method_parameters_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M([System.Runtime.InteropServices.In,
                System.Runtime.InteropServices.Out] ref int value) { }↑
                }
                """,
                """
                class C
                {
                    void M(
                        [
                            System.Runtime.InteropServices.In,
                            System.Runtime.InteropServices.Out
                        ]
                        ref int value
                    )
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "Historical detached parameter target must retain its extra entry level after list movement"
    )]
    public Task Fix_detached_parameter_target_recalculates_two_level_entry_offset() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M([
                param: System.Runtime.InteropServices.In] int value) { }↑
                }
                """,
                """
                class C
                {
                    void M(
                        [
                            param:
                                System.Runtime.InteropServices.In
                        ]
                        int value
                    )
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(DelegateDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "Historical parameter attribute/exterior interaction, not a plain entry-start permutation"
    )]
    public Task Fix_delegate_parameter_attribute_without_broader_host_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                delegate void D↓([System.Runtime.InteropServices.In]
                int value)↑;
                """,
                """
                delegate void D(
                    [System.Runtime.InteropServices.In]
                    int value
                );
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Literal,
        ExplicitUniqueAttribute = "Historical multiline default must reconcile containing-list and attribute baselines in one fix"
    )]
    public Task Fix_multiline_parameter_default_literal_reconciles_list_and_attribute_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M([System.Runtime.InteropServices.In] string value = @"first
                  last") { }↑
                }
                """,
                """
                class C
                {
                    void M(
                        [System.Runtime.InteropServices.In]
                        string value = @"first
                  last"
                    )
                    { }
                }
                """
            );
}
