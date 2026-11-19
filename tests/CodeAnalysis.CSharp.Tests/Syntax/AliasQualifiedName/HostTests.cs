using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AliasQualifiedName;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(AliasQualifiedNameSyntax),
        typeof(UsingDirectiveSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_using_alias_target_joins_separator_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using Text = ↓global::
                System↑.String;
            """,
            """
            using Text = global::System.String;
            """
        );

    [Test]
    [TestArea(
        typeof(AliasQualifiedNameSyntax),
        typeof(MemberAccessExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_access_receiver_joins_separator_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    ↓global
                        ::System↑.Console.WriteLine();
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    global::System.Console.WriteLine();
                }
            }
            """
        );
}
