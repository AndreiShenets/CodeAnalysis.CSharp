using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeArgumentList;

public class ProtectedContextTests
{
    [Test]
    public Task No_diagnostic_for_global_alias_and_static_using_interiors() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .WithIndentSize(2)
            .VerifyAsync(
                """
                global using GlobalPair = System.Tuple
                <int,
                         string>;
                global using static System.Collections.Generic.Comparer
                <int>;
                using Pair = System.Tuple
                     <int,
                string>;
                using static System.Collections.Generic.EqualityComparer
                <int>;

                class C { }
                """
            );

    [Test]
    public Task Fix_ordinary_list_preserves_all_generic_using_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓global using GlobalPair = System.Tuple
                <int,
                         string>;
                global using static System.Collections.Generic.Comparer
                <int>;
                using Pair = System.Tuple
                     <int,
                string>;
                using static System.Collections.Generic.EqualityComparer
                <int>;

                class C
                {
                    System.Tuple<int,
                string> value;
                }↑
                """,
                """
                global using GlobalPair = System.Tuple
                <int,
                         string>;
                global using static System.Collections.Generic.Comparer
                <int>;
                using Pair = System.Tuple
                     <int,
                string>;
                using static System.Collections.Generic.EqualityComparer
                <int>;

                class C
                {
                    System.Tuple<
                        int,
                        string
                    > value;
                }
                """
            );

    [Test]
    public Task Fix_explicit_lf_preserves_mixed_using_interior_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓global using Pair = System.Tuple\r\n<int,\rstring>;\nusing static System.Collections.Generic.Comparer\r\n<int>;\nclass C\n{\n    System.Tuple<int,\r\nstring> value;\n}↑",
                "global using Pair = System.Tuple\r\n<int,\rstring>;\nusing static System.Collections.Generic.Comparer\r\n<int>;\nclass C\n{\n    System.Tuple<\n        int,\n        string\n    > value;\n}"
            );

    [Test]
    public Task No_diagnostic_for_line_and_block_documentation_generic_crefs()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest()
                .WithMaxLineLength(20)
                .WithIndentSize(2);

        test.CompilerDiagnostics = CompilerDiagnostics.All;
        test.SolutionTransforms.Add(
            (solution, projectId) =>
                solution.WithProjectParseOptions(
                    projectId,
                    ((CSharpParseOptions)solution.GetProject(projectId)!.ParseOptions!)
                        .WithLanguageVersion(LanguageVersion.CSharp14)
                        .WithDocumentationMode(Microsoft.CodeAnalysis.DocumentationMode.Diagnose)
                )
        );

        return test.VerifyAsync(
            """
            /// <summary>
            /// <see cref="System.Tuple
            ///      {T1,
            /// T2}"/>
            /// <see cref="C.M
            ///     {T}"/>
            /// </summary>
            class C
            {
              /** <summary><see cref="System.Tuple
                 {T1,
                         T2}"/></summary> */
              void N() { }

              void M<T>() { }
            }
            """
        );
    }

    [Test]
    public Task Fix_ordinary_list_preserves_line_and_block_documentation_generic_crefs() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                /// <summary>
                /// <see cref="System.Tuple
                ///      {T1,
                /// T2}"/>
                /// <see cref="C.M
                ///     {T}"/>
                /// </summary>
                ↓class C
                {
                    /** <summary><see cref="System.Tuple
                     {T1,
                             T2}"/></summary> */
                    System.Tuple<int,
                string> value;

                    void M<T>() { }
                }↑
                """,
                """
                /// <summary>
                /// <see cref="System.Tuple
                ///      {T1,
                /// T2}"/>
                /// <see cref="C.M
                ///     {T}"/>
                /// </summary>
                class C
                {
                    /** <summary><see cref="System.Tuple
                     {T1,
                             T2}"/></summary> */
                    System.Tuple<
                        int,
                        string
                    > value;

                    void M<T>() { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_extension_member_cref_type_arguments()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test = StructuralHonestyAnalyzer.CreateTest();
        test.CompilerDiagnostics = CompilerDiagnostics.All;
        test.SolutionTransforms.Add(
            (solution, projectId) =>
                solution.WithProjectParseOptions(
                    projectId,
                    ((CSharpParseOptions)solution.GetProject(projectId)!.ParseOptions!)
                        .WithLanguageVersion(LanguageVersion.CSharp14)
                        .WithDocumentationMode(Microsoft.CodeAnalysis.DocumentationMode.Diagnose)
                )
        );

        return test.VerifyAsync(
            """
            /// <summary>
            /// <see cref="Extensions.extension
            /// {T
            /// }(System.Collections.Generic.IEnumerable
            /// {T}).Touch()"/>
            /// </summary>
            static class Extensions
            {
                extension<T>(System.Collections.Generic.IEnumerable<T> values)
                {
                    public void Touch() { }
                }
            }
            """
        );
    }

    [Test]
    public Task Fix_explicit_lf_preserves_documentation_interior_crlf_and_cr() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "/// <summary><see cref=\"System.Tuple\r\n/// {T1,\r/// T2}\"/></summary>\r\n↓class C\n{\n    /** <summary><see cref=\"System.Tuple\r {T1,\r\nT2}\"/></summary> */\n    System.Tuple<int,\rstring> value;\n}↑",
                "/// <summary><see cref=\"System.Tuple\r\n/// {T1,\r/// T2}\"/></summary>\r\nclass C\n{\n    /** <summary><see cref=\"System.Tuple\r {T1,\r\nT2}\"/></summary> */\n    System.Tuple<\n        int,\n        string\n    > value;\n}"
            );
}
