using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.ConstructorInitializer;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public async Task Inline_initializer_inherits_current_parameter_component_start()
    {
        ConstructorInitializerSyntax initializer =
            CSharpSyntaxTree.ParseFirst<ConstructorInitializerSyntax>(
                """
                class C
                {
                    public
                        C() : base(1) { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(initializer)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(initializer.ColonToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(initializer.ThisOrBaseKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(initializer.ArgumentList)).IsEqualTo(2u);
    }

    [Test]
    public async Task Trailing_colon_separated_keyword_and_protected_opener_use_flat_continuation()
    {
        ConstructorInitializerSyntax initializer =
            CSharpSyntaxTree.ParseFirst<ConstructorInitializerSyntax>(
                """
                class C
                {
                    C() :
                        this // arguments
                        (1) { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(initializer)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(initializer.ColonToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(initializer.ThisOrBaseKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(initializer.ArgumentList)).IsEqualTo(2u);
    }

    [Test]
    public async Task Leading_colon_and_protected_keyword_do_not_stack_continuations()
    {
        ConstructorInitializerSyntax initializer =
            CSharpSyntaxTree.ParseFirst<ConstructorInitializerSyntax>(
                """
                class C
                {
                    public
                        C()
                        : // target
                        this(1) { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(initializer)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(initializer.ThisOrBaseKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(initializer.ArgumentList)).IsEqualTo(2u);
    }
}
