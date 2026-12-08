using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FunctionPointerParameter;

public class BaselineTests
{
    [Test]
    public async Task GetIndentCount_for_separated_type_uses_entry_continuation()
    {
        FunctionPointerParameterListSyntax list =
            CSharpSyntaxTree.ParseFirst<FunctionPointerParameterListSyntax>(
                """
                unsafe class C
                {
                    delegate*<
                        ref
                int,
                        in int,
                        void
                    > callback;
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list.Parameters[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(list.Parameters[0].Type))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(list.Parameters[1].Type))
            .IsEqualTo(2u);
    }
}
