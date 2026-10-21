using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeArgumentList;

public class OwnershipTests
{
    [Test]
    public Task Fix_composes_protected_detached_opener_and_list_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple // name-owned guard
                        <int,
                string> value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple // name-owned guard
                        <
                            int,
                            string
                        > value;
                }
                """
            );

    [Test]
    public Task Fix_composes_nested_generic_list_normalization() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple<System.Collections.Generic.List<
                 int
                   >, string> value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple<
                        System.Collections.Generic.List<
                            int
                        >,
                        string
                    > value;
                }
                """
            );

    [Test]
    public Task Fix_preserves_tuple_array_and_nullable_type_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple<(int first,
                 string second)[
                ], int
                  ?> value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple<
                        (int first,
                 string second)[
                ],
                        int
                  ?
                    > value;
                }
                """
            );

    [Test]
    public Task Fix_irregular_nested_list_inside_canonical_outer_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple<
                        System.Collections.Generic.List<
                 int

                   >,
                        string
                    > value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple<
                        System.Collections.Generic.List<
                            int
                        >,
                        string
                    > value;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_canonical_composed_nested_lists() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                System.Tuple<
                    System.Collections.Generic.List<
                        int
                    >,
                    string
                > value;
            }
            """
        );

    [Test]
    public Task Fix_joins_generic_opener_without_chopping_for_multiline_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    /* exterior
                     unchanged */ System.Tuple

                  <int, string>  /* exterior
                     unchanged */ value;
                }↑
                """,
                """
                class C
                {
                    /* exterior
                     unchanged */ System.Tuple<int, string>  /* exterior
                     unchanged */ value;
                }
                """
            );

    [Test]
    public Task Fix_preserves_opener_documentation_attributes_and_siblings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    /// <summary>Keep documentation.</summary>
                    [System.Obsolete]
                    System.Tuple  /* name */ <int,
                string>  /* suffix */ value;


                  int sibling;
                }↑
                """,
                """
                class C
                {
                    /// <summary>Keep documentation.</summary>
                    [System.Obsolete]
                    System.Tuple  /* name */ <
                        int,
                        string
                    >  /* suffix */ value;


                  int sibling;
                }
                """
            );
}
