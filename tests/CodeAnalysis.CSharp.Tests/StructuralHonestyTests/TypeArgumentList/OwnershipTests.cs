using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeArgumentList;

public class OwnershipTests
{
    [Test]
    public Task Fix_uses_parent_established_protected_detached_opener_baseline() =>
        T<ContinuedListOnlyAnalyzer, KindOnlyFixProvider<ContinuedListOnlyAnalyzer>>.CreateTest()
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
    public Task Fix_preserves_nested_generic_interiors_without_subtree_shift() =>
        T<ListOnlyAnalyzer, KindOnlyFixProvider<ListOnlyAnalyzer>>.CreateTest()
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
        T<ListOnlyAnalyzer, KindOnlyFixProvider<ListOnlyAnalyzer>>.CreateTest()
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
    public Task No_diagnostic_for_canonical_boundaries_with_irregular_delegated_entry() =>
        ListOnlyAnalyzer.VerifyAsync(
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
    public Task No_diagnostic_for_parent_owned_opener_or_multiline_exterior() =>
        ListOnlyAnalyzer.VerifyAsync(
            """
            class C
            {
                /* exterior
                 unchanged */ System.Tuple

              <int, string>  /* exterior
                 unchanged */ value;
            }
            """
        );

    [Test]
    public Task Fix_preserves_opener_documentation_attributes_and_siblings() =>
        T<ListOnlyAnalyzer, KindOnlyFixProvider<ListOnlyAnalyzer>>.CreateTest()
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
