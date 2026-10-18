using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeArgumentList;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterConstraintClause;

public class OwnershipTests
{
    [Test]
    public Task Fix_clause_preserves_documentation_attributes_and_adjacent_declarations() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                /// <summary>
                ///   Exact documentation.
                /// </summary>
                ↓[System.Obsolete(/* attribute
                  interior */ "legacy")]
                class C<T>
                    where T : class,
                new()

                  { }


                struct S { }↑
                """,
                """
                /// <summary>
                ///   Exact documentation.
                /// </summary>
                [
                    System.Obsolete(/* attribute
                  interior */ "legacy")
                ]
                class C<T>
                    where T
                        : class,
                        new()

                  { }


                struct S { }
                """
            );

    [Test]
    public Task Fix_separated_sibling_clause_uses_parent_established_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U>
                    where T : class
                    where U : class,
                new()
                { }↑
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
    public Task Fix_span_multiline_type_constraint_preserves_all_interior_bytes_kind_only() =>
        T<ClauseOnlyAnalyzer, KindOnlyFixProvider<ClauseOnlyAnalyzer>>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓struct S<T>
                    where T : System.Collections.Generic.IEnumerable<

                  int /* interior
                 unchanged */
                  >
                { }↑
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
                ↓class C<T>
                    where T : class, new
                  (

                   )
                { }↑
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
                ↓class C<T>
                    where T : System.IDisposable
                 ?, allows
                 ref

                  struct
                { }↑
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
    public Task Fix_class_normalizes_clause_starts_preserving_final_exterior_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U>

                   where T : class,
                new() // parent-owned

                 where U : class

                  { }↑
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
    public Task Fix_clause_after_continued_type_name_preserves_parent_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓public class
                  C<T>
                        where T : class,
                new() { }↑
                """,
                """
                public class
                  C<T>
                        where T
                            : class,
                            new() { }
                """
            );

    [Test]
    public Task Fix_opaque_nullable_keyword_constraint_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                #nullable enable
                ↓class C<T>
                    where T : class
                 ?, new()
                { }↑
                """,
                """
                #nullable enable
                class C<T>
                    where T
                        : class
                 ?,
                        new()
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_canonical_keyword_and_unmanaged_constraints() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            #nullable enable
            class C<T, U, V, W>
                where T
                    : class?
                where U
                    : struct
                where V
                    : unmanaged
                where W
                    : notnull
            { }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_default_constraint() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            #nullable enable
            abstract class Base
            {
                public abstract void M<T>(T? value);
            }
            class Derived : Base
            {
                public override void M<T>(T? value)
                    where T
                        : default
                { }
            }
            """
        );

    [Test]
    public Task Fix_unmanaged_keyword_with_separated_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓struct S<T>
                    where
                T : unmanaged
                { }↑
                """,
                """
                struct S<T>
                    where
                        T
                        : unmanaged
                { }
                """
            );

    [Test]
    public Task Fix_default_constraint_in_compiling_override() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                #nullable enable
                ↓abstract class Base
                {
                    public abstract void M<T>(T? value);
                }
                class Derived : Base
                {
                    public override void M<T>(T? value)
                        where
                T : default
                    { }
                }↑
                """,
                """
                #nullable enable
                abstract class Base
                {
                    public abstract void M<T>(T? value);
                }
                class Derived : Base
                {
                    public override void M<T>(T? value)
                        where
                            T
                            : default
                    { }
                }
                """
            );

    [Test]
    public Task Fix_struct_section_places_clause_and_preserves_body_suffix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓struct S<T> where T : class,
                new() /* exterior */  { }↑
                """,
                """
                struct S<T>
                    where T
                        : class,
                        new() /* exterior */  { }
                """
            );
}
