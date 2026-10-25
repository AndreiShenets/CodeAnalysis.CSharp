using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.CompilationUnit;

public class ConfigurationTests
{
    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        IndentSize = 2
    )]
    public Task Fix_two_space_indentation_composes_root_member_parameter_and_body_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                    ↓class C
                {
                void M(
                int value) { }
                } class D { }↑
                """,
                """
                class C
                {
                  void M(
                    int value
                  )
                  { }
                }
                class D { }
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        IndentStyle = Indentation.Tab,
        IndentSize = 3
    )]
    public Task Fix_tab_indentation_composes_root_member_parameter_and_body_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                	↓class C
                {
                   void M(
                      int value) { }
                } class D { }↑
                """,
                """
                class C
                {
                	void M(
                		int value
                	)
                	{ }
                }
                class D { }
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        IndentSize = 2
    )]
    public Task No_diagnostic_for_composed_two_space_indentation() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                class C
                {
                  void M(
                    int value
                  )
                  { }
                }
                class D { }
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        IndentStyle = Indentation.Tab,
        IndentSize = 3
    )]
    public Task No_diagnostic_for_composed_tab_indentation() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                class C
                {
                	void M(
                		int value
                	)
                	{ }
                }
                class D { }
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Settings = SettingsInput.InvalidIndentStyle
    )]
    public Task Fix_invalid_indent_style_uses_spaces_after_root_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("invalid")
            .VerifyAsync(
                """
                	↓class C
                {
                	void M() { }
                } class D { }↑
                """,
                """
                class C
                {
                    void M() { }
                }
                class D { }
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Settings = SettingsInput.InvalidNumeric
    )]
    public Task Fix_invalid_numeric_settings_use_defaults_in_child_composition()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest().WithFixIterations();

        test.TestState.AnalyzerConfigFiles.Add(
            (
                "/0/.editorconfig",
                SourceText.From(
                    """
                    root = true
                    [*.cs]
                    indent_size = 0
                    max_line_length = unset
                    """
                )
            )
        );

        return test.VerifyAsync(
            """
                ↓class C
            {
              void M() { }
            } class D { }↑
            """,
            """
            class C
            {
                void M() { }
            }
            class D { }
            """
        );
    }
}
