using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.CompilationUnit;

[Skip("All current test classes are temporarily skipped.")]
public class BoundaryTests
{
    [Test]
    public Task Diagnostic_for_same_line_root_members() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓class A { } class B { }↑
            """
        );

    [Test]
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
    public Task Fix_extern_entries_and_section_transitions()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest().WithFixIterations();

        test.TestState.AdditionalReferences.Add(
            MetadataReference.CreateFromFile(typeof(StructuralHonestyAnalyzer).Assembly.Location).WithAliases(["First", "Second"]));

        return test.VerifyAsync(
            """
                ↓extern alias First; extern alias Second; using System; [assembly: CLSCompliant(true)] class C { }↑
            """,
            """
            extern alias First;
            extern alias Second;
            using System;
            [assembly: CLSCompliant(true)] class C { }
            """
        );
    }

    [Test]
    public Task Fix_single_extern_without_following_sections()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest().WithFixIterations();

        test.TestState.AdditionalReferences.Add(
            MetadataReference.CreateFromFile(typeof(StructuralHonestyAnalyzer).Assembly.Location).WithAliases(["First"]));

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
    public Task Fix_extern_to_member_without_using_or_attribute_sections()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest().WithFixIterations();

        test.TestState.AdditionalReferences.Add(
            MetadataReference.CreateFromFile(typeof(StructuralHonestyAnalyzer).Assembly.Location).WithAliases(["First"]));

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
    public Task Fix_extern_to_attributes_without_using_or_member_sections()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest().WithFixIterations();

        test.TestState.AdditionalReferences.Add(
            MetadataReference.CreateFromFile(typeof(StructuralHonestyAnalyzer).Assembly.Location).WithAliases(["First"]));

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
    public Task Fix_first_entry_preserves_file_header_and_blank_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """

                    // File header.


                    ↓using System;

                    class A { }
                ↑
                """,
                """

                // File header.


                using System;

                class A { }

                """
            );

    [Test]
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
