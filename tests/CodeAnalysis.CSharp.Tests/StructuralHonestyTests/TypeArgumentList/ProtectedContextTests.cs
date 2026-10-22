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
