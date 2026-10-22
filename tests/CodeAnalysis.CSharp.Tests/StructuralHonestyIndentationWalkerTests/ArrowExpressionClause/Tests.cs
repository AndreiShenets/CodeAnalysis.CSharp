using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.ArrowExpressionClause;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    [Arguments(
        """
        namespace N
        {
            class C
            {
                [System.Obsolete]
                C()
                    => // body
                    System.GC.KeepAlive(this);
            }
        }
        """,
        2u,
        3u
    )]
    [Arguments(
        """
        namespace N
        {
            class C
            {
                [System.Obsolete] int P
                    => // body
                    0;
            }
        }
        """,
        2u,
        3u
    )]
    [Arguments(
        """
        namespace N
        {
            class C
            {
                [System.Obsolete]
                int this[int value]
                    => // body
                    value;
            }
        }
        """,
        2u,
        3u
    )]
    [Arguments(
        """
        namespace N
        {
            class C
            {
                int P
                {
                    [System.Runtime.CompilerServices.CompilerGenerated]
                    get
                        => // body
                        0;
                }
            }
        }
        """,
        3u,
        4u
    )]
    [Arguments(
        """
        namespace N
        {
            class C
            {
                ~C()
                    => // body
                    System.GC.KeepAlive(this);
            }
        }
        """,
        2u,
        3u
    )]
    [Arguments(
        """
        namespace N
        {
            class C
            {
                public static C operator +(C left, C right)
                    => // body
                    left;
            }
        }
        """,
        2u,
        3u
    )]
    [Arguments(
        """
        namespace N
        {
            class C
            {
                public static implicit operator int(C value)
                    => // body
                    0;
            }
        }
        """,
        2u,
        3u
    )]
    [Arguments(
        """
        namespace N
        {
            class C
            {
                void M()
                {
                    static int Local()
                        => // body
                        0;
                }
            }
        }
        """,
        3u,
        4u
    )]
    public async Task GetIndentCount_for_separated_expression_nests_below_leading_arrow_in_any_query_order(
        string source,
        uint hostIndent,
        uint continuationIndent
    )
    {
        ArrowExpressionClauseSyntax node = CSharpSyntaxTree.ParseFirst<ArrowExpressionClauseSyntax>(source);
        SyntaxNode host = node.Parent!;
        StructuralHonestyIndentationWalker expressionFirst = new(CancellationToken.None);
        StructuralHonestyIndentationWalker hostFirst = new(CancellationToken.None);

        await Assert.That(expressionFirst.GetIndentCount(node.Expression)).IsEqualTo(continuationIndent + 1);
        await Assert.That(expressionFirst.GetIndentCount(node)).IsEqualTo(continuationIndent);
        await Assert.That(expressionFirst.GetIndentCount(host)).IsEqualTo(hostIndent);
        await Assert.That(hostFirst.GetIndentCount(host)).IsEqualTo(hostIndent);
        await Assert.That(hostFirst.GetIndentCount(node)).IsEqualTo(continuationIndent);
        await Assert.That(hostFirst.GetIndentCount(node.Expression)).IsEqualTo(continuationIndent + 1);
        await Assert.That(expressionFirst.GetIndentCount(node.Expression)).IsEqualTo(continuationIndent + 1);
    }
}
