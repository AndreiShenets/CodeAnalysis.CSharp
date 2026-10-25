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
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Boundaries = Boundary.BetweenEntries | Boundary.BetweenSections | Boundary.EndOfFile,
        InputEndOfLine = InputLineEnding.Mixed,
        FinalNewline = FinalNewline.Present
    )]
    public Task Fix_explicit_lf_normalizes_existing_and_introduced_boundaries_but_not_eof() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓using System; using System.Collections.Generic;\r\nclass A { }\rclass B { }\r\n↑",
                "using System;\nusing System.Collections.Generic;\nclass A { }\nclass B { }\r\n"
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
        EndOfLine = LineEnding.CrLf,
        Boundaries = Boundary.BetweenEntries | Boundary.BetweenSections | Boundary.EndOfFile,
        InputEndOfLine = InputLineEnding.Mixed,
        FinalNewline = FinalNewline.Present
    )]
    public Task Fix_explicit_crlf_normalizes_existing_and_introduced_boundaries_but_not_eof() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓using System; using System.Collections.Generic;\nclass A { }\rclass B { }\n↑",
                "using System;\r\nusing System.Collections.Generic;\r\nclass A { }\r\nclass B { }\n"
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
        EndOfLine = LineEnding.Cr,
        Boundaries = Boundary.BetweenEntries | Boundary.BetweenSections | Boundary.EndOfFile,
        InputEndOfLine = InputLineEnding.Mixed,
        FinalNewline = FinalNewline.Present
    )]
    public Task Fix_explicit_cr_normalizes_existing_and_introduced_boundaries_but_not_eof() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓using System; using System.Collections.Generic;\r\nclass A { }\nclass B { }\r\n↑",
                "using System;\rusing System.Collections.Generic;\rclass A { }\rclass B { }\r\n"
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
        EndOfLine = LineEnding.Lf,
        Boundaries = Boundary.BetweenSections | Boundary.EndOfFile,
        FinalNewline = FinalNewline.Present
    )]
    public Task No_diagnostic_for_lf_boundaries_with_crlf_eof() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithEndOfLine("lf")
            .VerifyAsync("using System;\nclass A { }\r\n");

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.CrLf,
        Boundaries = Boundary.BetweenSections | Boundary.EndOfFile,
        FinalNewline = FinalNewline.Present
    )]
    public Task No_diagnostic_for_crlf_boundaries_with_cr_eof() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithEndOfLine("crlf")
            .VerifyAsync("using System;\r\nclass A { }\r");

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Cr,
        Boundaries = Boundary.BetweenSections | Boundary.EndOfFile,
        FinalNewline = FinalNewline.Present
    )]
    public Task No_diagnostic_for_cr_boundaries_with_lf_eof() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithEndOfLine("cr")
            .VerifyAsync("using System;\rclass A { }\n");

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Boundaries = Boundary.BetweenEntries | Boundary.BetweenSections,
        InputEndOfLine = InputLineEnding.Lf
    )]
    public Task Fix_infers_lf_for_introduced_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "// header\n↓using System; using System.Collections.Generic;\nclass A { } class B { }↑",
                "// header\nusing System;\nusing System.Collections.Generic;\nclass A { }\nclass B { }"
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
        Boundaries = Boundary.BetweenEntries | Boundary.BetweenSections,
        InputEndOfLine = InputLineEnding.CrLf
    )]
    public Task Fix_infers_crlf_for_introduced_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "// header\r\n↓using System; using System.Collections.Generic;\r\nclass A { } class B { }↑",
                "// header\r\nusing System;\r\nusing System.Collections.Generic;\r\nclass A { }\r\nclass B { }"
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
        Boundaries = Boundary.BetweenEntries | Boundary.BetweenSections,
        InputEndOfLine = InputLineEnding.Cr
    )]
    public Task Fix_infers_cr_for_introduced_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "// header\r↓using System; using System.Collections.Generic;\rclass A { } class B { }↑",
                "// header\rusing System;\rusing System.Collections.Generic;\rclass A { }\rclass B { }"
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Boundaries = Boundary.BetweenEntries,
        InputEndOfLine = InputLineEnding.None
    )]
    public Task Fix_without_source_ending_introduces_lf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync("↓class A { } class B { }↑", "class A { }\nclass B { }");

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Boundaries = Boundary.BetweenEntries | Boundary.BetweenSections,
        InputEndOfLine = InputLineEnding.Mixed,
        Settings = SettingsInput.InvalidEndOfLine
    )]
    public Task Fix_invalid_eol_infers_first_source_ending_without_normalizing_existing_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("invalid")
            .VerifyAsync(
                "// header\r\n↓using System; using System.Collections.Generic;\nclass A { } class B { }\r↑",
                "// header\r\nusing System;\r\nusing System.Collections.Generic;\nclass A { }\r\nclass B { }\r"
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Boundaries = Boundary.BetweenSections,
        InputEndOfLine = InputLineEnding.None,
        Settings = SettingsInput.InvalidEndOfLine
    )]
    public Task Fix_invalid_eol_without_source_ending_falls_back_to_lf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("invalid")
            .VerifyAsync("↓using System; class A { }↑", "using System;\nclass A { }");

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Boundaries = Boundary.BetweenEntries | Boundary.BetweenSections,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task No_diagnostic_for_inferred_mixed_existing_endings() =>
        StructuralHonestyAnalyzer.VerifyAsync("using System;\r\nusing System.Collections.Generic;\nclass A { }\rclass B { }");

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Entry = typeof(UsingDirectiveSyntax),
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries | Boundary.ChildInterior,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task Fix_explicit_eol_changes_root_boundaries_without_normalizing_using_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "    ↓using\r\n  System; using\r System.Collections.Generic;\r\nclass A { }↑",
                "using\r\n  System;\nusing\r System.Collections.Generic;\nclass A { }"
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
        IndentSize = 2,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries | Boundary.ChildInterior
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
        IndentSize = 3,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries | Boundary.ChildInterior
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
        IndentSize = 2,
        Boundaries = Boundary.BetweenEntries | Boundary.ChildInterior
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
        IndentSize = 3,
        Boundaries = Boundary.BetweenEntries | Boundary.ChildInterior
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
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries | Boundary.ChildInterior,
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
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries | Boundary.ChildInterior,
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
