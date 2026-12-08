using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FunctionPointerUnmanagedCallingConventionList;

public class BaselineTests
{
    [Test]
    public async Task GetIndentCount_for_entries_and_commas_uses_opener_line_plus_one_and_closer_opener_line()
    {
        FunctionPointerUnmanagedCallingConventionListSyntax list =
            CSharpSyntaxTree.ParseFirst<FunctionPointerUnmanagedCallingConventionListSyntax>(
                """
                unsafe class C
                {
                    delegate* unmanaged[
                Cdecl
                ,
                SuppressGCTransition
                            ]<int, void> callback;
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert
            .That(baselines.GetBaseline(list.CallingConventions[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(list.CallingConventions.GetSeparator(0)))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(list.CallingConventions[1]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(list.CloseBracketToken))
            .IsEqualTo(1u);
    }
}
