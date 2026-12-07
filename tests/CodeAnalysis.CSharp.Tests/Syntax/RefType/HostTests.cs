using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RefType;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(RefTypeSyntax),
            typeof(ParenthesizedLambdaExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_already_continued_lambda_uses_its_own_host_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            delegate ref readonly int Result();

            class C
            {
                void M()
                {
                    Result action =
                        static ↓ref
            readonly
            int↑ () => throw new System.Exception();
                }
            }
            """,
            """
            delegate ref readonly int Result();

            class C
            {
                void M()
                {
                    Result action =
                        static ref
                            readonly
                            int () => throw new System.Exception();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(RefTypeSyntax),
            typeof(ScopedTypeSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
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
    [
        TestArea(
            typeof(RefTypeSyntax),
            typeof(ForStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_scoped_for_initializer_continues_ref_one_level_beyond_its_section_start() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    int value = 0;

                    ↓for (
                        scoped
                        ref
            readonly
            int alias = ref value; false;)
                    { }↑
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
                            int alias = ref value;
                        false;
                    )
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(RefTypeSyntax),
            typeof(ForEachStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_foreach_section_leading_ref_continues_type_one_level_beyond() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(Values values)
                {
                    ↓foreach (ref readonly
            int item in values)
                    { }↑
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
                    foreach (
                        ref readonly
                            int item
                        in values
                    )
                    { }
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
}
