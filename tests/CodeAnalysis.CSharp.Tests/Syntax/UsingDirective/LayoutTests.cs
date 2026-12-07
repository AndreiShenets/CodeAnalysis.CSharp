using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.UsingDirective;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(UsingDirectiveSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task No_diagnostic_for_inline_ordinary_global_static_alias_and_unsafe_forms()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest();

        test.SolutionTransforms
            .Add(
                (solution, projectId) =>
                    solution.WithProjectCompilationOptions(
                        projectId,
                        (
                            (CSharpCompilationOptions)solution.GetProject(projectId)!.CompilationOptions!
                        ).WithAllowUnsafe(true)
                    )
            );

        return test.VerifyAsync(
            """
            global using System.Collections.Specialized;
            global using static System.Globalization.CultureInfo;
            global using GlobalName = System.Collections.Generic;
            global using unsafe GlobalPointer = int*;
            global using static unsafe System.Math;
            using System.Collections;
            using static System.Console;
            using Name = System.Collections.Specialized;
            using Text = string /* target */  ;
            using Numbers = int[];
            using Pair = (int First, int Second);
            using unsafe Pointer = int*;
            using static unsafe System.Environment;
            """
        );
    }

    [Test]
    [
        TestArea(
            typeof(UsingDirectiveSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_authored_headers_and_alias_targets_use_structural_continuations_and_join_semicolons()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        test.SolutionTransforms
            .Add(
                (solution, projectId) =>
                    solution.WithProjectCompilationOptions(
                        projectId,
                        (
                            (CSharpCompilationOptions)solution.GetProject(projectId)!.CompilationOptions!
                        ).WithAllowUnsafe(true)
                    )
            );

        return test.VerifyAsync(
            """
            ↓global


                    using

                        static
                            unsafe

                                System.Math


                    ;↑
            ↓using

                    Text =

                        System.String

                    ;↑
            """,
            """
            global
                using
                static
                unsafe
                System.Math;
            using
                Text =
                    System.String;
            """
        );
    }

    [Test]
    [
        TestArea(
            typeof(UsingDirectiveSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_authored_alias_continuation_or_multiline_delegated_interiors() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using
                Name = System.Collections.Specialized;
            using Pair
                = (
                    int First,
                    int Second
                );
            """
        );

    [Test]
    [
        TestArea(
            typeof(UsingDirectiveSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_alias_and_target_starts_and_lone_equals_without_shifting_target_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓using
                    Pair
                        =

                        (
                        int First,
                        int Second
                    )

                    ;↑
            """,
            """
            using
                Pair =
                    (
                        int First,
                        int Second
                    );
            """
        );

    [Test]
    [
        TestArea(
            typeof(UsingDirectiveSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_after_alias_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                global using System.Collections.Specialized;
                global using static System.Globalization.CultureInfo;
                global using unsafe Pointer = int*;
                using static unsafe System.Math;
                ↓using Pair =(int First, int Second);↑
                ↓using Numbers =int[];↑
                """,
                """
                global using System.Collections.Specialized;
                global using static System.Globalization.CultureInfo;
                global using unsafe Pointer = int*;
                using static unsafe System.Math;
                using Pair = (int First, int Second);
                using Numbers = int[];
                """
            );

    [Test]
    [
        TestArea(
            typeof(UsingDirectiveSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_between_header_parts_and_before_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                ↓global	 using   System.Collections.Specialized  ;↑
                ↓global   using   static   System.Globalization.CultureInfo  ;↑
                ↓global   using   unsafe   Pointer =   int*  ;↑
                ↓using   static   unsafe   System.Math  ;↑
                ↓using   Pair =   (int First, int Second)  ;↑
                ↓using   Numbers =   int[]  ;↑
                """,
                """
                global using System.Collections.Specialized;
                global using static System.Globalization.CultureInfo;
                global using unsafe Pointer = int*;
                using static unsafe System.Math;
                using Pair = (int First, int Second);
                using Numbers = int[];
                """
            );
}
