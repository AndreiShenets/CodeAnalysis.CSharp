using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AccessorDeclaration;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(AccessorDeclarationSyntax),
        typeof(AccessorListSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_fitting_compact_accessors_of_all_five_kinds() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public int P { [System.Obsolete] get; private init; }
                public int Q { get; protected internal set; }
                public event System.Action E { add { } remove { } }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AccessorDeclarationSyntax),
        typeof(PropertyDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_header_breaks_use_one_flat_continuation_and_remove_structural_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int P
                {
                    get;
                    ↓protected // access

            internal
            // accessor keyword
                            set;↑
                }
            }
            """,
            """
            class C
            {
                public int P
                {
                    get;
                    protected // access
                        internal
                        // accessor keyword
                        set;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(AccessorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty
    )]
    public Task Fix_multiline_header_moves_compact_empty_block_intact_to_accessor_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int P
                {
                    get => 0;
                    ↓protected
                        internal set { }↑
                }
            }
            """,
            """
            class C
            {
                public int P
                {
                    get => 0;
                    protected
                        internal set
                    { }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(AccessorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_multiline_block_start_moves_below_keyword_without_changing_preformatted_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int P
                {
                    ↓get {
                        return 0;
                    }↑
                }
            }
            """,
            """
            class C
            {
                public int P
                {
                    get
                    {
                        return 0;
                    }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(AccessorDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty
    )]
    public Task No_diagnostic_when_only_attributes_are_multiline_preserves_compact_body_placement() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public int P
                {
                    get => 0;
                    [
                        System.Diagnostics.DebuggerStepThrough
                    ]
                    private set { }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(AccessorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_multiline_accessor_splits_whole_attribute_sequence_at_accessor_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int P
                {
                    ↓[System.Obsolete][System.Diagnostics.DebuggerStepThrough] get =>
                        0;↑
                }
            }
            """,
            """
            class C
            {
                public int P
                {
                    [System.Obsolete]
                    [System.Diagnostics.DebuggerStepThrough]
                    get =>
                        0;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(AccessorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_authored_attribute_separation_preserves_grouping_and_resets_first_modifier_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int P
                {
                    get;
                    ↓[System.Obsolete]

                    [System.Diagnostics.DebuggerStepThrough] protected internal set;↑
                }
            }
            """,
            """
            class C
            {
                public int P
                {
                    get;
                    [System.Obsolete]

                    [System.Diagnostics.DebuggerStepThrough]
                    protected internal set;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(EventDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_multiline_add_accessor_splits_only_its_own_attribute_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public event System.Action E
                {
                    ↓[System.Diagnostics.DebuggerHidden][System.Diagnostics.DebuggerStepThrough] add
                    {
                        System.GC.KeepAlive(value);
                    }↑
                    [System.Diagnostics.DebuggerHidden] remove { }
                }
            }
            """,
            """
            class C
            {
                public event System.Action E
                {
                    [System.Diagnostics.DebuggerHidden]
                    [System.Diagnostics.DebuggerStepThrough]
                    add
                    {
                        System.GC.KeepAlive(value);
                    }
                    [System.Diagnostics.DebuggerHidden] remove { }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AccessorDeclarationSyntax),
        typeof(PropertyDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_bodyless_get_and_init_terminators_use_accessor_baseline_not_header_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int P
                {
                    ↓get


                            ;↑
                    ↓private
                        init


                            ;↑
                }
            }
            """,
            """
            class C
            {
                public int P
                {
                    get
                    ;
                    private
                        init
                    ;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(AccessorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_add_and_remove_arrow_starts_and_standalone_terminators_have_distinct_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public event System.Action E
                {
                    ↓add

                            => System.GC.KeepAlive(value)

                            ;↑
                    ↓remove
                => System.GC.KeepAlive(value)
                            ;↑
                }
            }
            """,
            """
            class C
            {
                public event System.Action E
                {
                    add
                        => System.GC.KeepAlive(value)
                    ;
                    remove
                        => System.GC.KeepAlive(value)
                    ;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(IndexerDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant
    )]
    public Task No_diagnostic_for_preformatted_indexer_arrows_preserves_authored_positions_and_multiline_expression() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public int this[int index]
                {
                    get =>
                        System.Math.Max(index, 0);
                    private
                        set => System.GC.KeepAlive(value);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AccessorDeclarationSyntax),
        typeof(AccessorListSyntax),
        AssertionKind.Fix,
        Trigger.MissingWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_missing_whitespace_between_accessor_parts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int P { ↓[System.Obsolete]get;↑ init; }

                public int Q { ↓get=> 0;↑ ↓private set{ }↑ }

                public int R { get => 0; ↓init=> _ = value;↑ }

                public event System.Action E { ↓add{ }↑ ↓remove{ }↑ }
            }
            """,
            """
            class C
            {
                public int P { [System.Obsolete] get; init; }

                public int Q { get => 0; private set { } }

                public int R { get => 0; init => _ = value; }

                public event System.Action E { add { } remove { } }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AccessorDeclarationSyntax),
        typeof(AccessorListSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_excess_whitespace_between_accessor_parts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using O = System.ObsoleteAttribute;
            using S = System.Diagnostics.DebuggerStepThroughAttribute;

            class C
            {
                public int P { ↓[O]	 [S]  get ;↑ ↓private  init ;↑ }

                public int Q { ↓get	 => 0 ;↑ ↓protected  internal  set  { }↑ }

                public event System.Action E { ↓add  { }↑ ↓remove  { }↑ }
            }
            """,
            """
            using O = System.ObsoleteAttribute;
            using S = System.Diagnostics.DebuggerStepThroughAttribute;

            class C
            {
                public int P { [O][S] get; private init; }

                public int Q { get => 0; protected internal set { } }

                public event System.Action E { add { } remove { } }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AccessorDeclarationSyntax),
        typeof(AccessorListSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "Gap between attribute list and modifier"
    )]
    public Task Fix_excess_whitespace_after_accessor_attribute_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int P { get; ↓[System.Obsolete]  private set;↑ }
            }
            """,
            """
            class C
            {
                public int P { get; [System.Obsolete] private set; }
            }
            """
        );
}
