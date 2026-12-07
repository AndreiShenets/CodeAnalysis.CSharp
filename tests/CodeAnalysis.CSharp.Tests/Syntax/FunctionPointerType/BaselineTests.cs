using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FunctionPointerType;

public class BaselineTests
{
    [Test]
    public async Task GetIndentCount_for_separated_parts_uses_type_baseline_plus_one_and_inline_parts_inherit()
    {
        FunctionPointerTypeSyntax[] types =
            CSharpSyntaxTree
                .ParseText(
                    """
                    unsafe class C
                    {
                        delegate* managed<int, void> inline;

                        delegate // first
                    * // second
                                managed // third
                    <int, void> guarded;
                    }
                    """
                )
                .GetRoot()
                .DescendantNodes()
                .OfType<FunctionPointerTypeSyntax>()
                .ToArray();

        StructuralBaselines baselines = new();

        await Assert
            .That(baselines.GetBaseline(types[0].CallingConvention))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(types[0].ParameterList))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(types[1].AsteriskToken))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(types[1].CallingConvention))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(types[1].ParameterList))
            .IsEqualTo(2u);
    }
}
