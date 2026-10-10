using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RefType;

public class OwnershipTests
{
    [Test]
    public Task Fix_generic_type_start_preserves_irregular_delegated_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    delegate ↓ref
                readonly
                System.Collections.Generic.Dictionary<
                 string,

                   /* argument
                 unchanged */ int
                >↑ D();
                }
                """,
                """
                class C
                {
                    delegate ref
                        readonly
                        System.Collections.Generic.Dictionary<
                 string,

                   /* argument
                 unchanged */ int
                > D();
                }
                """
            );

    [Test]
    public Task Fix_tuple_type_start_preserves_irregular_delegated_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    delegate ↓ref readonly
                (
                 int first,

                   int second
                )↑ D();
                }
                """,
                """
                class C
                {
                    delegate ref readonly
                        (
                 int first,

                   int second
                ) D();
                }
                """
            );

    [Test]
    public Task Fix_qualified_type_start_preserves_name_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    delegate ↓ref
                System

                 . /* qualification */ String↑ D();
                }
                """,
                """
                class C
                {
                    delegate ref
                        System

                 . /* qualification */ String D();
                }
                """
            );

    [Test]
    public Task Fix_array_type_start_preserves_rank_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    delegate ↓ref readonly
                int[
                 /* rank */ ,

                ]↑ D();
                }
                """,
                """
                class C
                {
                    delegate ref readonly
                        int[
                 /* rank */ ,

                ] D();
                }
                """
            );

    [Test]
    public Task Fix_nullable_type_start_preserves_child_boundary_and_comments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    delegate ↓ref
                int

                  /* nullable
                 unchanged */ ?↑ D();
                }
                """,
                """
                class C
                {
                    delegate ref
                        int

                  /* nullable
                 unchanged */ ? D();
                }
                """
            );

    [Test]
    public Task Fix_generic_type_start_preserves_delegated_directives_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                "class C\n{\n    delegate ↓ref\nSystem.Collections.Generic.Dictionary<\n \t#if FIRST  \r\n int,\n  #else \r disabled\n\n #endif \r\n string>↑ D();\n}",
                "class C\n{\n    delegate ref\n        System.Collections.Generic.Dictionary<\n \t#if FIRST  \r\n int,\n  #else \r disabled\n\n #endif \r\n string> D();\n}"
            );

    [Test]
    public Task Fix_generic_type_start_preserves_delegated_directives_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .WithPreprocessorSymbols()
            .VerifyAsync(
                "class C\n{\n    delegate ↓ref readonly\nSystem.Collections.Generic.Dictionary<\n \t#if FIRST  \r\n disabled\n\n  #else \r int,\n #endif \r\n string>↑ D();\n}",
                "class C\n{\n    delegate ref readonly\r\n        System.Collections.Generic.Dictionary<\n \t#if FIRST  \r\n disabled\n\n  #else \r int,\n #endif \r\n string> D();\n}"
            );
}
