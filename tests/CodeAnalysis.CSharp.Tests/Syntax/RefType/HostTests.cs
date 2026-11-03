using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RefType;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_declaration_leading_ref_uses_the_method_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓ref
            readonly
            int↑ M()
                {
                    throw new System.Exception();
                }
            }
            """,
            """
            class C
            {
                ref
                    readonly
                    int M()
                {
                    throw new System.Exception();
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_already_continued_bodyless_return_does_not_add_another_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            abstract class C
            {
                public
                    abstract
                    ↓ref

            readonly
            int↑ M();
            }
            """,
            """
            abstract class C
            {
                public
                    abstract
                    ref
                    readonly
                    int M();
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(LocalFunctionStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_nested_local_function_resolves_its_own_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    static
                        ↓ref
            readonly
            int↑ Local()
                    {
                        throw new System.Exception();
                    }
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    static
                        ref
                        readonly
                        int Local()
                    {
                        throw new System.Exception();
                    }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(DelegateDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_return_below_delegate_keeps_one_flat_header_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            public
                delegate
                ↓ref
            readonly
            int↑
                D();
            """,
            """
            public
                delegate
                ref
                readonly
                int
                D();
            """
        );

    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(IndexerDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_indexer_type_already_on_a_continuation_keeps_internal_parts_at_that_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            abstract class C
            {
                public abstract
                    ↓ref
            readonly
            int↑ this[int index] { get; }
            }
            """,
            """
            abstract class C
            {
                public abstract
                    ref
                    readonly
                    int this[int index] { get; }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_ref_field_internal_parts_do_not_move_the_declarator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ref struct C
            {
                public ↓ref
            readonly
            int↑ Field;
            }
            """,
            """
            ref struct C
            {
                public ref
                    readonly
                    int Field;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(LocalDeclarationStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_ref_local_uses_the_statement_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    int value = 0;

                    ↓ref
            readonly
            int↑ alias = ref value;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    int value = 0;

                    ref
                        readonly
                        int alias = ref value;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(ScopedTypeSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_scoped_ref_local_does_not_add_a_wrapper_or_successive_break_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    int value = 0;

                    scoped
                        ↓ref
            readonly
            int↑ alias = ref value;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    int value = 0;

                    scoped
                        ref
                        readonly
                        int alias = ref value;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(GlobalStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_top_level_scoped_ref_internal_continuation_starts_one_level_beyond_root() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                int value = 0;

                scoped ↓ref
                readonly
                int↑ alias = ref value;
                """,
                """
                int value = 0;

                scoped ref
                    readonly
                    int alias = ref value;
                """
            );

    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(ForStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_continued_for_initializer_uses_the_statement_host_not_an_extra_declaration_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    int value = 0;

                    for (
                        scoped
                        ↓ref
            readonly
            int↑ alias = ref value; false;) { }
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    int value = 0;

                    for (
                        scoped
                        ref
                        readonly
                        int alias = ref value; false;) { }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(ForEachStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_inline_foreach_type_uses_the_loop_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(Values values)
                {
                    foreach (↓ref
            readonly
            int↑ item in values) { }
                }
            }

            struct Values
            {
                public Enumerator GetEnumerator() => default;
            }

            struct Enumerator
            {
                public ref int Current => throw new System.Exception();
                public bool MoveNext() => false;
            }
            """,
            """
            class C
            {
                void M(Values values)
                {
                    foreach (ref
                        readonly
                        int item in values) { }
                }
            }

            struct Values
            {
                public Enumerator GetEnumerator() => default;
            }

            struct Enumerator
            {
                public ref int Current => throw new System.Exception();
                public bool MoveNext() => false;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(ParenthesizedLambdaExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_continued_lambda_establishes_its_own_internal_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            delegate ref readonly int D();

            class C
            {
                void M()
                {
                    D action =
                        static ↓ref
            readonly
            int↑ () => throw new System.Exception();
                }
            }
            """,
            """
            delegate ref readonly int D();

            class C
            {
                void M()
                {
                    D action =
                        static ref
                            readonly
                            int () => throw new System.Exception();
                }
            }
            """
        );
}
