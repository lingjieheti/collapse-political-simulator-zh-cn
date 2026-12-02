using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

static partial class BuildSaveNameLayout
{
    static void PatchRegionMembershipBadge(ModuleDefinition game, TypeDefinition source, TypeDefinition helpers)
    {
        var region = game.GetType("RegionWindowController");
        var create = region.Methods.Single(m => m.Name == "CreateWindowBadge" && m.Parameters.Count == 4);
        var replacement = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "CreateRegionMembershipBadge"));
        create.Body = new MethodBody(create);
        var il = create.Body.GetILProcessor();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldfld, region.Fields.Single(f => f.Name == "spriteRenderer"));
        foreach (var parameter in create.Parameters)
            il.Emit(OpCodes.Ldarg, parameter);
        il.Emit(OpCodes.Call, replacement);
        il.Emit(OpCodes.Ret);
    }

    static void PatchRegionProjectActions(ModuleDefinition game, TypeDefinition source, TypeDefinition helpers)
    {
        var region = game.GetType("RegionWindowController");
        var guard = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "BlockDuplicateRegionProject"));
        foreach (string name in new[] { "IButtonPressReceiver.OnButtonDown", "IButtonPressReceiver.OnButtonEnter" })
        {
            var method = region.Methods.Single(m => m.Name == name);
            var il = method.Body.GetILProcessor();
            var start = method.Body.Instructions[0];
            il.InsertBefore(start, Instruction.Create(OpCodes.Ldarg_0));
            il.InsertBefore(start, Instruction.Create(OpCodes.Ldarg_1));
            il.InsertBefore(start, Instruction.Create(name.EndsWith("Down") ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0));
            il.InsertBefore(start, Instruction.Create(OpCodes.Call, guard));
            il.InsertBefore(start, Instruction.Create(OpCodes.Brfalse, start));
            il.InsertBefore(start, Instruction.Create(OpCodes.Ret));
        }

        // New slots use -100, demolished slots use -1. Both accept a new project.
        var selector = region.Methods.Single(m => m.Name == "RepaintBuildingsSelect");
        var empty = selector.Body.Instructions.Single(i => i.OpCode == OpCodes.Ldc_I4_S && (sbyte)i.Operand == -100);
        if (empty.Previous.OpCode != OpCodes.Ldelem_I4 ||
            (empty.Next.OpCode != OpCodes.Beq_S && empty.Next.OpCode != OpCodes.Beq))
            throw new InvalidDataException("Unexpected regional project slot check");
        empty.OpCode = OpCodes.Ldc_I4_0;
        empty.Operand = null;
        empty.Next.OpCode = OpCodes.Blt;
    }
}
