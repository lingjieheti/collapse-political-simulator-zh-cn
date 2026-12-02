using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

static partial class BuildSaveNameLayout
{
    static void PatchRegionMapReadability(ModuleDefinition game, TypeDefinition source, TypeDefinition helpers)
    {
        var draw = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "DrawRegionChartTicks"));
        var refresh = game.GetType("StatisticsRegionController").Methods.Single(m => m.Name == "Repaint");
        var calls = refresh.Body.Instructions.Where(i => i.OpCode == OpCodes.Callvirt &&
            ((MethodReference)i.Operand).FullName == "System.Void Total2::MakeShkalsByMyslef(System.Single,System.Single)").ToArray();
        if (calls.Length != 3) throw new InvalidDataException("Unexpected number of regional chart scales");
        foreach (var call in calls) {
            call.OpCode = OpCodes.Call;
            call.Operand = draw;
        }
    }
}
