using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ConstructorDeclaration;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(ConstructorDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_partial_defining_and_implementing_constructor_headers_independently() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                partial class C
                {
                    ↓public
                partial C(int value)
                        ;↑

                    public partial C(int value) { }

                    public partial C(string value);

                    ↓public partial
                C(string value) { }↑
                }
                """,
                """
                partial class C
                {
                    public
                        partial C(int value)
                    ;

                    public partial C(int value) { }

                    public partial C(string value);

                    public partial
                        C(string value)
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ConstructorDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty
    )]
    public Task Fix_extern_partial_implementation_and_defining_semicolons() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                partial class C
                {
                    ↓public partial C()
                        ;↑

                    ↓public extern
                partial C()
                        ;↑
                }
                """,
                """
                partial class C
                {
                    public partial C()
                    ;

                    public extern
                        partial C()
                    ;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ConstructorDeclarationSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_struct_instance_and_static_constructors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                struct S
                {
                    ↓public
                S() { }↑

                    ↓static
                S() { }↑
                }
                """,
                """
                struct S
                {
                    public
                        S()
                    { }

                    static
                        S()
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ConstructorDeclarationSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_interface_static_constructor() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                interface I
                {
                    ↓static
                I() { }↑
                }
                """,
                """
                interface I
                {
                    static
                        I()
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ConstructorDeclarationSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_record_copy_and_primary_type_secondary_constructors_with_preformatted_children() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                record R(int Value)
                {
                    ↓protected
                R(R other)
                    {
                        Value = other.Value;
                    }↑

                    ↓public
                R() : this(0) { }↑
                }

                class C(int value)
                {
                    ↓public
                C() : this(0) { }↑
                }

                record struct S(int Value)
                {
                    ↓public
                S() : this(0) { }↑
                }
                """,
                """
                record R(int Value)
                {
                    protected
                        R(R other)
                    {
                        Value = other.Value;
                    }

                    public
                        R()
                        : this(0)
                    { }
                }

                class C(int value)
                {
                    public
                        C()
                        : this(0)
                    { }
                }

                record struct S(int Value)
                {
                    public
                        S()
                        : this(0)
                    { }
                }
                """
            );
}
