using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.AttributeList;

public partial class HostTests
{
    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_whole_sequence_on_otherwise_unformatted_struct() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)]
                   struct S { }↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                struct S { }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_class_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)]
                class C { }↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                class C { }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_interface_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)]
                interface I { }↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                interface I { }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Record class"
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_record_class_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)]
                record R;↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                record R;
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Record struct"
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_record_struct_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)]
                record struct R;↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                record struct R;
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(DelegateDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_delegate_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)]
                delegate void D();↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                delegate void D();
                """
            );

    [Test]
    [TestArea(
        typeof(MemberDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "Compact attributed host families"
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task No_diagnostic_for_short_inline_host_families() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [System.Obsolete] class C { }

            [System.Obsolete] struct S { }
            [System.Obsolete] interface I { }
            [System.Obsolete] record R;
            [System.Obsolete] record struct RS;
            [System.Obsolete] delegate void D();
            """
        );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_field_sequence_preserves_neighbor() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete][System.NonSerialized]
                int field;

                    int neighbor;
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.NonSerialized]
                    int field;

                    int neighbor;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(EventFieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_event_field_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete][field: System.NonSerialized]
                event System.Action E;
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [field: System.NonSerialized]
                    event System.Action E;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(PropertyDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_property_sequence_without_broader_header_formatting() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete][System.CLSCompliant(false)]
                public
                 int P => 0;
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    public
                 int P => 0;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(IndexerDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_indexer_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete][System.CLSCompliant(false)]
                public int this[int i] => i;
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    public int this[int i] => i;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(AccessorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_accessor_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    int P
                    {
                        [System.Obsolete][System.Diagnostics.DebuggerStepThrough]
                get => 0;
                    }
                }↑
                """,
                """
                class C
                {
                    int P
                    {
                        [System.Obsolete]
                        [System.Diagnostics.DebuggerStepThrough]
                        get => 0;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(EnumMemberDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_enum_member_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓enum E
                {
                    [System.Obsolete][System.CLSCompliant(false)]
                A = 1,
                    B = 2
                }↑
                """,
                """
                enum E
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    A = 1,
                    B = 2
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(EnumDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_enum_declaration_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)]
                enum E { A }↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                enum E { A }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(EventDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_event_declaration_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete][System.CLSCompliant(false)]
                event System.Action E { add { } remove { } }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    event System.Action E { add { } remove { } }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MemberDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "Compact attributed member families"
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task No_diagnostic_for_compact_attributed_member_families() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                [System.Obsolete] int field;
                [System.Obsolete] event System.Action E;
                [System.Obsolete] int P { [System.Obsolete] get => 0; }
                [System.Obsolete] int this[int i] => i;
                [System.Obsolete] C() { }
                [System.Obsolete] ~C() { }
                [System.Obsolete] public static C operator +(C x, C y) => x;
                [System.Obsolete] public static explicit operator int(C x) => 0;
            }

            enum E { [System.Obsolete] A }
            """
        );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_method_sequence_from_final_boundary_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete][System.CLSCompliant(false)]
                    void M() { }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    void M() { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_constructor_sequence_preserves_compact_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete][System.CLSCompliant(false)]
                    C() { }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    C() { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(LocalFunctionStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_local_function_sequence_at_statement_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    void M()
                    {
                        [System.Obsolete][System.Diagnostics.DebuggerStepThrough]
                static void Local() { }
                    }
                }↑
                """,
                """
                class C
                {
                    void M()
                    {
                        [System.Obsolete]
                        [System.Diagnostics.DebuggerStepThrough]
                        static void Local() { }
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(DestructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_destructor_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete][System.Diagnostics.DebuggerStepThrough]
                ~C() { }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.Diagnostics.DebuggerStepThrough]
                    ~C() { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(OperatorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_operator_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete][System.CLSCompliant(false)]
                public static C operator +(C x, C y) => x;
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    public static C operator +(C x, C y) => x;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ConversionOperatorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_conversion_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete][System.CLSCompliant(false)]
                public static explicit operator int(C x) => 0;
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    public static explicit operator int(C x) => 0;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ParenthesizedLambdaExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_parenthesized_lambda_sequence_preserves_first_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Func<int> f = [System.Diagnostics.DebuggerStepThrough]
                [System.Diagnostics.DebuggerNonUserCode] () => 0;
                }↑
                """,
                """
                class C
                {
                    System.Func<int> f = [System.Diagnostics.DebuggerStepThrough]
                    [System.Diagnostics.DebuggerNonUserCode]
                    () => 0;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ParameterSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_indexer_parameter_without_bracketed_list_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    int this[[System.Runtime.InteropServices.In]
                int i] => i;
                }↑
                """,
                """
                class C
                {
                    int this[[System.Runtime.InteropServices.In]
                    int i] => i;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        FinalNewline = FinalNewline.Absent
    )]
    public Task Fix_assembly_and_module_sequence_at_eof_without_final_newline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[assembly: System.CLSCompliant(false)][module:
                System.Security.UnverifiableCode]↑
                """,
                """
                [assembly: System.CLSCompliant(false)]
                [module:
                    System.Security.UnverifiableCode
                ]
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_compilation_unit_sequence_with_following_member() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓using System;
                [assembly: CLSCompliant(false)]
                [module: System.Security.UnverifiableCode] class C { }↑
                """,
                """
                using System;

                [assembly: CLSCompliant(false)]
                [module: System.Security.UnverifiableCode]

                class C { }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        FinalNewline = FinalNewline.Absent
    )]
    public Task No_diagnostic_for_short_assembly_and_module_sequence_at_eof() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [assembly: System.CLSCompliant(false)]
            [module: System.Security.UnverifiableCode]
            """
        );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.Documentation | TriviaKind.MultilineComment | TriviaKind.LineComment,
        Gaps = Gap.MultipleBlankLines
    )]
    [Skip("Deferred until owning host top-down migration: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_preserves_exterior_grouping_and_comment_ownership() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                /// <summary>Exterior documentation.</summary>
                ↓[System.Obsolete] /* attached
                 exact */ [System.CLSCompliant(false)]


                // next list
                [System.Serializable] // serialization

                // declaration
                   class C { }


                class Neighbor { }↑
                """,
                """
                /// <summary>Exterior documentation.</summary>
                [System.Obsolete] /* attached
                 exact */
                [System.CLSCompliant(false)]


                // next list
                [System.Serializable] // serialization

                // declaration
                class C { }


                class Neighbor { }
                """
            );
}
