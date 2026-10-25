using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.CompilationUnit;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Entry = typeof(ClassDeclarationSyntax),
        Items = ItemCount.Single,
        Boundaries = Boundary.FirstEntry
    )]
    public Task Fix_single_member_without_other_root_sections() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                    ↓class C { }↑
                """,
                """
                class C { }
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Entry = typeof(ClassDeclarationSyntax),
        Items = ItemCount.Single,
        Boundaries = Boundary.FirstEntry
    )]
    public Task No_diagnostic_for_single_member_without_other_root_sections() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C { }
            """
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
        Entry = typeof(AttributeListSyntax),
        Items = ItemCount.Single,
        Boundaries = Boundary.FirstEntry | Boundary.EndOfFile
    )]
    public Task Fix_single_assembly_attribute_without_other_root_sections() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                    ↓[assembly: System.CLSCompliant(true)]↑
                """,
                """
                [assembly: System.CLSCompliant(true)]
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Entry = typeof(AttributeListSyntax),
        Items = ItemCount.Single,
        Boundaries = Boundary.FirstEntry | Boundary.EndOfFile
    )]
    public Task No_diagnostic_for_single_assembly_attribute_without_other_root_sections() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [assembly: System.CLSCompliant(true)]
            """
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
        Entry = typeof(GlobalStatementSyntax),
        Items = ItemCount.Single,
        Boundaries = Boundary.FirstEntry
    )]
    public Task Fix_single_top_level_statement_without_other_root_sections() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                    ↓System.Console.WriteLine(1);↑
                """,
                """
                System.Console.WriteLine(1);
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Diagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Entry = typeof(ClassDeclarationSyntax),
        Items = ItemCount.Multiple,
        Boundaries = Boundary.BetweenEntries
    )]
    public Task Diagnostic_for_same_line_root_members() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓class A { } class B { }↑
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
        Items = ItemCount.Multiple,
        Boundaries = Boundary.BetweenEntries | Boundary.BetweenSections,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task No_diagnostic_for_separated_imports_and_members() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System;

            using System.Collections.Generic;


            class A { }
            class B { }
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
        Entry = typeof(MemberDeclarationSyntax),
        Items = ItemCount.Multiple,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries
    )]
    public Task Fix_all_regular_declaration_member_starts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                    ↓class C { } struct S { } interface I { } enum E { A } delegate void D();
                    record R; record struct RS; [System.Obsolete] class A { } namespace N { }↑
                """,
                """
                class C { }
                struct S { }
                interface I { }
                enum E { A }
                delegate void D();
                record R;
                record struct RS;
                [System.Obsolete] class A { }
                namespace N { }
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
        Entry = typeof(UsingDirectiveSyntax),
        Items = ItemCount.Multiple,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries
    )]
    public Task Fix_using_variants_without_reordering_or_interior_edits() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                    ↓global using System; global using static System.Math; global using Text = System.String;
                    using System.Collections.Generic; using static System.Console; using Alias = System.Int32;↑
                """,
                """
                global using System;
                global using static System.Math;
                global using Text = System.String;
                using System.Collections.Generic;
                using static System.Console;
                using Alias = System.Int32;
                """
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
        Entry = typeof(ExternAliasDirectiveSyntax),
        Items = ItemCount.Multiple,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries | Boundary.BetweenSections
    )]
    public Task Fix_extern_entries_and_section_transitions()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest().WithFixIterations();

        test.TestState.AdditionalReferences.Add(
            MetadataReference.CreateFromFile(typeof(StructuralHonestyAnalyzer).Assembly.Location).WithAliases(["First", "Second"])
        );

        return test.VerifyAsync(
            """
                ↓extern alias First; extern alias Second; using FirstNamespace = First::AndreiShenets.CodeAnalysis.CSharp; using SecondNamespace = Second::AndreiShenets.CodeAnalysis.CSharp; using System; [assembly: CLSCompliant(true)] class C { }↑
            """,
            """
            extern alias First;
            extern alias Second;
            using FirstNamespace = First::AndreiShenets.CodeAnalysis.CSharp;
            using SecondNamespace = Second::AndreiShenets.CodeAnalysis.CSharp;
            using System;
            [assembly: CLSCompliant(true)] class C { }
            """
        );
    }

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Entry = typeof(ExternAliasDirectiveSyntax),
        Items = ItemCount.Single,
        Boundaries = Boundary.FirstEntry
    )]
    public Task Fix_single_extern_without_following_sections()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest().WithFixIterations();

        test.TestState.AdditionalReferences.Add(
            MetadataReference.CreateFromFile(typeof(StructuralHonestyAnalyzer).Assembly.Location).WithAliases(["First"])
        );

        return test.VerifyAsync(
            """
                ↓extern alias First;↑
            """,
            """
            extern alias First;
            """
        );
    }

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Entry = typeof(MemberDeclarationSyntax),
        Items = ItemCount.Single,
        Boundaries = Boundary.BetweenSections
    )]
    public Task Fix_extern_to_member_without_using_or_attribute_sections()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest().WithFixIterations();

        test.TestState.AdditionalReferences.Add(
            MetadataReference.CreateFromFile(typeof(StructuralHonestyAnalyzer).Assembly.Location).WithAliases(["First"])
        );

        return test.VerifyAsync(
            """
            ↓extern alias First; class C { }↑
            """,
            """
            extern alias First;
            class C { }
            """
        );
    }

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Entry = typeof(AttributeListSyntax),
        Items = ItemCount.Single,
        Boundaries = Boundary.BetweenSections
    )]
    public Task Fix_extern_to_attributes_without_using_or_member_sections()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest().WithFixIterations();

        test.TestState.AdditionalReferences.Add(
            MetadataReference.CreateFromFile(typeof(StructuralHonestyAnalyzer).Assembly.Location).WithAliases(["First"])
        );

        return test.VerifyAsync(
            """
            ↓extern alias First; [assembly: System.CLSCompliant(true)]↑
            """,
            """
            extern alias First;
            [assembly: System.CLSCompliant(true)]
            """
        );
    }

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Entry = typeof(UsingDirectiveSyntax),
        Items = ItemCount.Single,
        Boundaries = Boundary.FirstEntry
    )]
    public Task Fix_single_using_without_following_sections() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                    ↓using System;↑
                """,
                """
                using System;
                """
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
        Items = ItemCount.Multiple,
        Boundaries = Boundary.BetweenEntries | Boundary.BetweenSections,
        Gaps = Gap.NoBlankLines
    )]
    public Task Fix_separates_imports_and_members_without_empty_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓using System; using System.Collections.Generic; class A { } class B { }↑
                """,
                """
                using System;
                using System.Collections.Generic;
                class A { }
                class B { }
                """
            );
}
