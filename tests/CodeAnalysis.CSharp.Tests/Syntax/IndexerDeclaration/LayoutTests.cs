using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.IndexerDeclaration;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(IndexerDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_accessors_and_authored_arrow_placements() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System;

            class C
            {
                [Obsolete] public int this[int i] { get => i; }

                public
                    int this[long i] => 0;

                public int this[short i]
                    => 0;

                public int this[byte i] =>
                    0;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(BracketedParameterListSyntax),
            typeof(IndexerDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_multiline_bracket_lists_and_comment_guarded_opener() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public int this[
                    int i
                ]
                    => i;

                public int this[
                    long i
                ]
                {
                    get => 0;
                }

                public int this // key
                    [string key] => 0;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(BracketedParameterListSyntax),
            typeof(IndexerDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_bracket_opener_reattaches_and_guarded_opener_uses_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            interface I
            {
                int this[int i] { get; }
            }

            class C : I
            {
                ↓public int this

                    [long i] => 0;↑

                ↓int I.this
                          [int i] => i;↑

                ↓public int this // key

                          [string key] => 0;↑
            }
            """,
            """
            interface I
            {
                int this[int i] { get; }
            }

            class C : I
            {
                public int this[long i] => 0;

                int I.this[int i] => i;

                public int this // key
                    [string key] => 0;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(IndexerDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_header_or_bracket_list_places_accessor_list_and_separates_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓[System.Obsolete][System.CLSCompliant(false)] public
              int this[int i] { get => i; }↑

                ↓[System.Obsolete] public int this[
                    long i
                ] { get => 0; }↑
            }
            """,
            """
            class C
            {
                [System.Obsolete]
                [System.CLSCompliant(false)]
                public
                    int this[int i]
                {
                    get => i;
                }

                [System.Obsolete]
                public int this[
                    long i
                ]
                {
                    get => 0;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(IndexerDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_separated_this_follows_specifier_start_and_preformatted_ref_readonly_type() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            interface I
            {
                int this[int i] { get; }
            }

            class C : I
            {
                static int value;

                ↓int I.
            this[int i] => i;↑

                ↓public ref
                    readonly
                    int
            this[long i] => ref value;↑
            }
            """,
            """
            interface I
            {
                int this[int i] { get; }
            }

            class C : I
            {
                static int value;

                int I.
                    this[int i] => i;

                public ref
                    readonly
                    int
                    this[long i] => ref value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(QualifiedNameSyntax),
            typeof(IndexerDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_multiline_return_type_separates_modifiers_and_name_component() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓public System.Collections.Generic.Dictionary<
                        string,
                        int
                    > this[int key] => null;↑
            }
            """,
            """
            class C
            {
                public
                    System.Collections.Generic.Dictionary<
                        string,
                        int
                    >
                    this[int key]
                        => null;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(IndexerDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_leading_arrow_and_standalone_terminator_use_distinct_indexer_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓int this[int i]

                            => i

                                ;↑
            }
            """,
            """
            class C
            {
                int this[int i]
                    => i
                ;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(IndexerDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_at_header_and_body_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;

            class C
            {
                ↓[Obsolete]public int this[int i]=> i;↑

                ↓public int this[long i]{ get => 0; }↑
            }
            """,
            """
            using System;

            class C
            {
                [Obsolete] public int this[int i] => i;

                public int this[long i] { get => 0; }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(IndexerDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_at_header_and_body_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;

            interface I
            {
                int this[int i] { get; }
            }

            class C : I
            {
                ↓[Obsolete]  	 public  int  this  [int i]  => i  ;↑

                ↓public  int  this  [long i]  { get => 0; }↑

                ↓int  I.  this  [int i]  => i  ;↑
            }
            """,
            """
            using System;

            interface I
            {
                int this[int i] { get; }
            }

            class C : I
            {
                [Obsolete] public int this[int i] => i;

                public int this[long i] { get => 0; }

                int I.this[int i] => i;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(IndexerDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_joinable_type_breaks_keep_compact_accessors_and_arrow_on_the_header_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓int
                        []↑ this[int i] { get => []; }

                    int this[↓int
                        []↑ i] => 0;
                }
                """,
                """
                class C
                {
                    int[] this[int i] { get => []; }

                    int this[int[] i] => 0;
                }
                """
            );
}
