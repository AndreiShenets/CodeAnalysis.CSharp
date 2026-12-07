using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AttributeList;

public partial class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_short_inline_lists_regardless_of_entry_count() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [assembly: System.CLSCompliant(true), System.Reflection.AssemblyTitle("")]
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task No_diagnostic_for_canonical_single_entry_list() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [assembly:
                System.CLSCompliant(true)
            ]
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_inline_target_and_delegated_argument_layout() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [assembly: System.Reflection.AssemblyTitle("")]
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            ExplicitUniqueAttribute = "Inline target: entries at B+1"
        )
    ]
    public Task Fix_inline_target_keeps_one_entry_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[assembly: System.CLSCompliant(true)
                    ]↑
                """,
                """
                [assembly:
                    System.CLSCompliant(true)
                ]
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            ExplicitUniqueAttribute = "Detached target: entries at B+2"
        )
    ]
    public Task Fix_detached_target_keeps_two_entry_levels() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[
                assembly: System.CLSCompliant(true)]↑
                """,
                """
                [
                    assembly:
                        System.CLSCompliant(true)
                ]
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_at_brackets_target_and_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓[assembly:System.CLSCompliant(true),System.Reflection.AssemblyTitle("")]↑
            """,
            """
            [assembly: System.CLSCompliant(true), System.Reflection.AssemblyTitle("")]
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_brackets_target_and_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓[	assembly:  System.CLSCompliant(true) ,  System.Reflection.AssemblyTitle("") ]↑

            ↓[ System.Obsolete]↑
            class C { }
            """,
            """
            [assembly: System.CLSCompliant(true), System.Reflection.AssemblyTitle("")]

            [System.Obsolete]
            class C { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.WhitespaceOnlyLines
        )
    ]
    public Task Fix_blank_lines_between_attribute_lists_and_declaration_are_removed() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;
            using System.Diagnostics;

            class C
            {
                ↓[Obsolete]

                [DebuggerStepThrough]
              
                void M() { }↑
            }
            """,
            """
            using System;
            using System.Diagnostics;

            class C
            {
                [Obsolete]
                [DebuggerStepThrough]
                void M() { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_blank_lines_around_comment_between_attribute_lists_are_removed() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;
            using System.Diagnostics;

            class C
            {
                ↓[Obsolete]

                // keep

                [DebuggerStepThrough]
                void M() { }↑
            }
            """,
            """
            using System;
            using System.Diagnostics;

            class C
            {
                [Obsolete]
                // keep
                [DebuggerStepThrough]
                void M() { }
            }
            """
        );
}
