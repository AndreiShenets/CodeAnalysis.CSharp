using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.RecordDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public async Task GetIndentCount_section_uses_continued_record_name_instead_of_base_list()
    {
        RecordDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<RecordDeclarationSyntax>(
                """
                class Container
                {
                    public record class
                        R<T, U>(int Value)
                        : System.IComparable<R<T, U>>
                            where T : class
                            where U : class
                    {
                        public int CompareTo(R<T, U> other) => 0;
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.Identifier)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[1])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_section_siblings_ignore_previous_constraint_continuation()
    {
        RecordDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<RecordDeclarationSyntax>(
                """
                class Container
                {
                    record R<T, U>
                        where T
                            : class,
                            new()
                        where U
                            : class,
                            new();
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        TypeParameterConstraintClauseSyntax second = node.ConstraintClauses[1];

        await Assert.That(walker.GetIndentCount(second)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(second.ColonToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(second.Constraints[1])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(2u);
    }
}
