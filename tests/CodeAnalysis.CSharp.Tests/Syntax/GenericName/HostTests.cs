using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.GenericName;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(GenericNameSyntax),
            typeof(UsingDirectiveSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_using_alias_target_opener_joins() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using Items =
                System.Collections.Generic.↓List
                    <int>↑;
            """,
            """
            using Items =
                System.Collections.Generic.List<int>;
            """
        );

    [Test]
    [
        TestArea(
            typeof(GenericNameSyntax),
            typeof(CastExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_opener_joins_through_otherwise_unformatted_cast() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                object M()
                {
                    return (System.↓Tuple
                        <int>↑)null;
                }
            }
            """,
            """
            class C
            {
                object M()
                {
                    return (System.Tuple<int>)null;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(GenericNameSyntax),
            typeof(ExplicitInterfaceSpecifierSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_explicit_interface_name_opener_joins() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C : System.IEquatable<int>
            {
                bool System.↓IEquatable
                    <int>↑.Equals(int other) => true;
            }
            """,
            """
            class C : System.IEquatable<int>
            {
                bool System.IEquatable<int>.Equals(int other) => true;
            }
            """
        );
}
