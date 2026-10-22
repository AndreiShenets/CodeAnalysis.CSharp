using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeArgumentList;

public class UsingDirectiveTests
{
    [Test]
    public Task Fix_joined_static_using_remeasures_full_line_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(20)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓global using static System.Collections.Generic.Comparer
                <int>;↑
                """,
                """
                global using static System.Collections.Generic.Comparer<
                    int
                >;
                """
            );

    [Test]
    public Task Fix_global_alias_and_static_using_interiors_with_custom_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(20)
            .WithIndentSize(2)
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

                class C { }↑
                """,
                """
                global using GlobalPair = System.Tuple<
                  int,
                  string
                >;
                global using static System.Collections.Generic.Comparer<
                  int
                >;
                using Pair = System.Tuple<
                  int,
                  string
                >;
                using static System.Collections.Generic.EqualityComparer<
                  int
                >;

                class C { }
                """
            );

    [Test]
    public Task Fix_using_interiors_and_member_list_in_one_fix() =>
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
                global using GlobalPair = System.Tuple<
                    int,
                    string
                >;
                global using static System.Collections.Generic.Comparer<int>;
                using Pair = System.Tuple<
                    int,
                    string
                >;
                using static System.Collections.Generic.EqualityComparer<int>;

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
    public Task Fix_explicit_lf_normalizes_mixed_using_interior_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓global using Pair = System.Tuple\r\n<int,\rstring>;\nusing static System.Collections.Generic.Comparer\r\n<int>;\nclass C\n{\n    System.Tuple<int,\r\nstring> value;\n}↑",
                "global using Pair = System.Tuple<\n    int,\n    string\n>;\nusing static System.Collections.Generic.Comparer<int>;\nclass C\n{\n    System.Tuple<\n        int,\n        string\n    > value;\n}"
            );

    [Test]
    public Task No_diagnostic_for_using_alias_at_full_line_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(39)
            .VerifyAsync(
                """
                using Pair = System.Tuple<int, string>;
                """
            );

    [Test]
    public Task Fix_using_alias_one_character_over_full_line_width_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(38)
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓using Pair = System.Tuple<int, string>;↑
                """,
                """
                using Pair = System.Tuple<
                    int,
                    string
                >;
                """
            );

    [Test]
    public Task Fix_using_alias_comment_guarded_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓using Pair = System.Tuple // guard
                <int,
                string>;↑
                """,
                """
                using Pair = System.Tuple // guard
                    <
                        int,
                        string
                    >;
                """
            );

    [Test]
    public Task Fix_namespace_using_nested_types() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓namespace N
                {
                    using Pair = System.Tuple<int, System.Tuple
                <string,
                long>>;
                }↑
                """,
                """
                namespace N
                {
                    using Pair = System.Tuple<
                        int,
                        System.Tuple<
                            string,
                            long
                        >
                    >;
                }
                """
            );
}
