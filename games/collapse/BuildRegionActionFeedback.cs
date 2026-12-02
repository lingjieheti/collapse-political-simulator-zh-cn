using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

static partial class BuildSaveNameLayout
{
    static void PatchRegionActionFeedback(ModuleDefinition game, TypeDefinition source, TypeDefinition helpers)
    {
        CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "RegionRequirement"));
        CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "RegionActionAvailable"));
        var conditions = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "RegionActionConditions"));
        var refresh = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "RefreshRegionActionButtons"));
        var ink = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "RegionProjectHoverInk"));
        var region = game.GetType("RegionWindowController");
        var enter = region.Methods.Single(m => m.Name == "IButtonPressReceiver.OnButtonEnter");
        var instructions = enter.Body.Instructions;
        var start = instructions.Single(i => i.OpCode == OpCodes.Newarr && i.Operand.ToString() == "System.Boolean" &&
            i.Previous.OpCode == OpCodes.Ldc_I4_S && (sbyte)i.Previous.Operand == 10);
        var end = instructions.SkipWhile(i => i != start).First(i => i.OpCode == OpCodes.Newarr &&
            i.Operand.ToString() == "System.Boolean" && i.Previous.OpCode == OpCodes.Ldc_I4_2);
        // Keep the original hover routing and native effect suffix. Only the
        // eleven branches in the domestic regional-action block build these requirements.
        var shows = instructions.SkipWhile(i => i != start).TakeWhile(i => i != end)
            .Where(i => i.Operand is MethodReference && ((MethodReference)i.Operand).FullName ==
                "System.Void PopUpWindowManager::Show(System.String)").ToArray();
        if (shows.Length != 11) throw new InvalidDataException("Unexpected regional action hover block");
        var il = enter.Body.GetILProcessor();
        foreach (var show in shows) {
            il.InsertBefore(show, Instruction.Create(OpCodes.Ldarg_0));
            il.InsertBefore(show, Instruction.Create(OpCodes.Ldarg_1));
            il.InsertBefore(show, Instruction.Create(OpCodes.Call, conditions));
        }
        ExpandShortBranches(enter);

        var paint = region.Methods.Single(m => m.Name == "ButtonRepaint");
        il = paint.Body.GetILProcessor();
        foreach (var exit in paint.Body.Instructions.Where(i => i.OpCode == OpCodes.Ret).ToArray()) {
            exit.OpCode = OpCodes.Ldarg_0;
            var update = Instruction.Create(OpCodes.Call, refresh);
            il.InsertAfter(exit, update);
            il.InsertAfter(update, Instruction.Create(OpCodes.Ret));
        }
        ExpandShortBranches(paint);

        var hover = game.GetType("SimpleButtonScript").Methods.Single(m => m.Name == "OnMouseEnter");
        var color = hover.Body.Instructions.Single(i => i.OpCode == OpCodes.Ldfld &&
            ((FieldReference)i.Operand).Name == "text_on");
        il = hover.Body.GetILProcessor();
        var owner = Instruction.Create(OpCodes.Ldarg_0);
        il.InsertAfter(color, owner);
        il.InsertAfter(owner, Instruction.Create(OpCodes.Call, ink));
        ExpandShortBranches(hover);
    }
}
