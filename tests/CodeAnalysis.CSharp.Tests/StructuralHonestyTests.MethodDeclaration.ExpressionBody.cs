using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests;

public partial class StructuralHonestyTests
{
    [Test]
    public Task Log_method_declaration_trigger_lambda_body() =>
        StructuralHonestyAnalyzer.CreateTest().WithMaxLineLength(80).VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest() => GetValue(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11)↑;

                private static string GetValue(params int[] values) =>
                    string.Join(",", values);
            }
            """
        );
}
