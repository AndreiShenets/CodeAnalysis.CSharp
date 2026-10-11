using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterConstraintClause;

public class OwnershipTests
{
    [Test]
    public Task Fix_inline_sibling_after_single_line_clause_gets_parent_section_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T, U>
                    ↓where T : class↑ ↓where U : class,
                new()↑
                { }
                """,
                """
                class C<T, U>
                    where T : class
                    where U
                        : class,
                        new()
                { }
                """
            );

    [Test]
    public Task Fix_span_multiline_type_constraint_preserves_all_interior_bytes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                struct S<T>
                    ↓where T : System.Collections.Generic.IEnumerable<

                  int /* interior
                 unchanged */
                  >↑
                { }
                """,
                """
                struct S<T>
                    where T
                        : System.Collections.Generic.IEnumerable<

                  int /* interior
                 unchanged */
                  >
                { }
                """
            );

    [Test]
    public Task Fix_opaque_constructor_constraint_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T>
                    ↓where T : class, new
                  (

                   )↑
                { }
                """,
                """
                class C<T>
                    where T
                        : class,
                        new
                  (

                   )
                { }
                """
            );

    [Test]
    public Task Fix_opaque_nullable_and_anti_constraint_interiors()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest().WithFixIterations();

        test.ReferenceAssemblies = ReferenceAssemblies.Net.Net90;
        return test.VerifyAsync(
                """
                #nullable enable
                class C<T>
                    ↓where T : System.IDisposable
                 ?, allows
                 ref

                  struct↑
                { }
                """,
                """
                #nullable enable
                class C<T>
                    where T
                        : System.IDisposable
                 ?,
                        allows
                 ref

                  struct
                { }
                """
            );
    }

    [Test]
    public Task No_diagnostic_for_multiline_parent_owned_exterior_trivia() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            /* exterior
             * documentation */
            class C<T>
                // section-owned start
                where T : class /* exterior
             unchanged */

                { }
            """
        );

    [Test]
    public Task Fix_section_normalizes_clause_starts_but_preserves_final_exterior_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T, U>

                   ↓where T : class,
                new()↑ // parent-owned

                 ↓where U : class↑

                  { }
                """,
                """
                class C<T, U>
                    where T
                        : class,
                        new() // parent-owned
                    where U : class

                  { }
                """
            );

    [Test]
    public Task Fix_section_after_continued_type_name_preserves_name_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                public class
                  C<T> ↓where T : class,
                new()↑ { }
                """,
                """
                public class
                  C<T>
                        where T
                            : class,
                            new() { }
                """
            );
}
