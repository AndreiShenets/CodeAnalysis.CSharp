using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TypeParameterConstraintClause;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable when MethodDeclaration, LocalFunctionStatement and ExtensionBlockDeclaration migrations support "
        + "original-source diagnostic ownership and constraint-clause composition: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/273, "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/132 and "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/131"
    )]
    public Task Fix_clause_interiors_in_every_valid_host_at_established_section_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C<T>
                    ↓where T : class,
                new()↑
                { }

                struct S<T>
                    ↓where T : class,
                new()↑
                { }

                interface I<T>
                    ↓where T : class,
                new()↑
                { }

                record class RC<T>
                    ↓where T : class,
                new()↑;

                record struct RS<T>
                    ↓where T : class,
                new()↑;

                delegate void D<T>()
                    ↓where T : class,
                new()↑
                ;

                abstract class Methods
                {
                    public abstract void Abstract<T>()
                        ↓where T : class,
                new()↑;

                    public static extern void Extern<T>()
                        ↓where T : class,
                new()↑;

                    void Block<T>()
                        ↓where T : class,
                new()↑
                    { }

                    T Expression<T>()
                        ↓where T : class,
                new()↑
                        => new T();

                    void Outer()
                    {
                        void Local<T>()
                            ↓where T : class,
                new()↑
                        { }
                    }
                }

                interface IM
                {
                    void M<T>()
                        ↓where T : class,
                new()↑;
                }

                partial class Partial
                {
                    partial void M<T>()
                        ↓where T : class,
                new()↑;
                }

                static class Extensions
                {
                    extension<T>(T value)
                        ↓where T : class,
                System.IDisposable↑
                    {
                        public void DisposeNow() => value.Dispose();
                    }
                }
                """,
                """
                class C<T>
                    where T
                        : class,
                        new()
                { }

                struct S<T>
                    where T
                        : class,
                        new()
                { }

                interface I<T>
                    where T
                        : class,
                        new()
                { }

                record class RC<T>
                    where T
                        : class,
                        new();

                record struct RS<T>
                    where T
                        : class,
                        new();

                delegate void D<T>()
                    where T
                        : class,
                        new()
                ;

                abstract class Methods
                {
                    public abstract void Abstract<T>()
                        where T
                            : class,
                            new();

                    public static extern void Extern<T>()
                        where T
                            : class,
                            new();

                    void Block<T>()
                        where T
                            : class,
                            new()
                    { }

                    T Expression<T>()
                        where T
                            : class,
                            new()
                        => new T();

                    void Outer()
                    {
                        void Local<T>()
                            where T
                                : class,
                                new()
                        { }
                    }
                }

                interface IM
                {
                    void M<T>()
                        where T
                            : class,
                            new();
                }

                partial class Partial
                {
                    partial void M<T>()
                        where T
                            : class,
                            new();
                }

                static class Extensions
                {
                    extension<T>(T value)
                        where T
                            : class,
                            System.IDisposable
                    {
                        public void DisposeNow() => value.Dispose();
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_fitting_inline_clauses_in_every_valid_host() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C<T> where T : class, new() { }

            struct S<T> where T : class, new() { }
            interface I<T> where T : class, new() { }
            record R<T> where T : class, new();
            record class RC<T> where T : class, new();
            record struct RS<T> where T : class, new();
            delegate void D<T>() where T : class, new();

            abstract class Methods
            {
                public abstract void Abstract<T>() where T : class, new();
                public static extern void Extern<T>() where T : class, new();
                void Block<T>() where T : class, new() { }
                T Expression<T>() where T : class, new() => new T();

                void Outer()
                {
                    void Local<T>() where T : class, new() { }
                }
            }

            interface IM
            {
                void M<T>() where T : class, new();
            }

            partial class Partial
            {
                partial void M<T>() where T : class, new();
            }

            static class Extensions
            {
                extension<T>(T value) where T : class, System.IDisposable
                {
                    public void DisposeNow() => value.Dispose();
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.MultilineComment | TriviaKind.BlockComment,
        Gaps = Gap.SingleBlankLine
    )]
    [Skip(
        "Re-enable when MethodDeclaration migration supports constraint-section and guarded-arrow reconciliation "
        + "with original-source diagnostic ownership: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/273"
    )]
    public Task Fix_multiline_clause_reconciles_sibling_starts_and_guarded_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓T M<T, U>() where T
                            : class,
                            new() where U : class,
                new() /* header
                 unchanged */ => /* guard
                 exact */ /* next */

                new T();↑
                }
                """,
                """
                class C
                {
                    T M<T, U>()
                        where T
                            : class,
                            new()
                        where U
                            : class,
                            new() /* header
                 unchanged */
                        => /* guard
                 exact */ /* next */
                            new T();
                }
                """
            );
}
