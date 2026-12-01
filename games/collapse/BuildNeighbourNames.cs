using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

static partial class BuildSaveNameLayout
{
    static void PatchNeighbourNames(ModuleDefinition game, TypeDefinition source, TypeDefinition helpers)
    {
        CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "NeighbourTitle"));
        var hover = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "ShowNeighbourTitle"));
        CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "SpecialRegionTitle"));
        var special = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "ShowSpecialRegion"));
        var fit = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "FitDomesticRegionStats"));
        var flag = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "NeighbourFlagTitle"));
        var badge = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "NeighbourBadgeTitle"));
        var title = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "DrawNeighbourTitle"));
        var group = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "DiplomacyGroupTip"));
        var map = game.GetType("MapControllerScript");
        var enter = map.Methods.Single(m => m.Name == "ShowNeighbourMembershipTooltip");
        var il = enter.Body.GetILProcessor();
        var original = enter.Body.Instructions[0];
        il.InsertBefore(original, Instruction.Create(OpCodes.Ldarg_0));
        il.InsertBefore(original, Instruction.Create(OpCodes.Ldarg_1));
        il.InsertBefore(original, Instruction.Create(OpCodes.Call, hover));
        il.InsertBefore(original, Instruction.Create(OpCodes.Brfalse, original));
        il.InsertBefore(original, Instruction.Create(OpCodes.Ldarg_0));
        il.InsertBefore(original, Instruction.Create(OpCodes.Ldc_I4_1));
        il.InsertBefore(original, Instruction.Create(OpCodes.Stfld, map.Fields.Single(f => f.Name == "_membershipTooltipShown")));
        il.InsertBefore(original, Instruction.Create(OpCodes.Ret));

        // Region 5 has its own political-state array and no population row.
        // Let the native repaint run, then handle it before ordinary regions.
        var mapEnter = map.Methods.Single(m => m.Name == "RegionEnter");
        var repaint = mapEnter.Body.Instructions.Single(i => i.Operand is MethodReference &&
            ((MethodReference)i.Operand).Name == "RepaintMap");
        var afterRepaint = repaint.Next;
        il = mapEnter.Body.GetILProcessor();
        il.InsertBefore(afterRepaint, Instruction.Create(OpCodes.Ldarg_1));
        il.InsertBefore(afterRepaint, Instruction.Create(OpCodes.Ldarg_2));
        il.InsertBefore(afterRepaint, Instruction.Create(OpCodes.Call, special));
        il.InsertBefore(afterRepaint, Instruction.Create(OpCodes.Brfalse, afterRepaint));
        il.InsertBefore(afterRepaint, Instruction.Create(OpCodes.Ldarg_0));
        il.InsertBefore(afterRepaint, Instruction.Create(OpCodes.Ldc_I4_1));
        il.InsertBefore(afterRepaint, Instruction.Create(OpCodes.Stfld, map.Fields.Single(f => f.Name == "_domesticTooltipShown")));
        il.InsertBefore(afterRepaint, Instruction.Create(OpCodes.Ret));

        var region = game.GetType("RegionWindowController");
        var sizes = new FieldDefinition("chineseRegionStatSizes", FieldAttributes.Private, new ArrayType(game.TypeSystem.Single));
        region.Fields.Add(sizes);
        var tip = region.Methods.Single(m => m.HasBody && m.Body.Instructions.Any(i =>
            i.Operand is MethodReference && ((MethodReference)i.Operand).DeclaringType.Name == "CountryStateTooltip"));
        var build = tip.Body.Instructions.Single(i => i.Operand is MethodReference &&
            ((MethodReference)i.Operand).DeclaringType.Name == "CountryStateTooltip");
        var next = build.Next;
        il = tip.Body.GetILProcessor();
        il.InsertBefore(next, Instruction.Create(OpCodes.Ldarg_0));
        il.InsertBefore(next, Instruction.Create(OpCodes.Call, flag));
        ExpandShortBranches(tip);

        var badgeEnter = game.GetType("MembershipBadgeHover").Methods.Single(m => m.Name == "OnMouseEnter");
        var show = badgeEnter.Body.Instructions.Single(i => i.Operand is MethodReference &&
            ((MethodReference)i.Operand).DeclaringType.Name == "PopUpWindowManager" && ((MethodReference)i.Operand).Name == "Show");
        il = badgeEnter.Body.GetILProcessor();
        il.InsertBefore(show, Instruction.Create(OpCodes.Ldarg_0));
        il.InsertBefore(show, Instruction.Create(OpCodes.Call, badge));

        var update = region.Methods.Single(m => m.Name == "UpdateWindowBadges");
        var first = update.Body.Instructions[0];
        il = update.Body.GetILProcessor();
        il.InsertBefore(first, Instruction.Create(OpCodes.Ldarg_0));
        il.InsertBefore(first, Instruction.Create(OpCodes.Ldarg_1));
        il.InsertBefore(first, Instruction.Create(OpCodes.Call, title));
        var panelRepaint = region.Methods.Single(m => m.Name == "Repaint");
        il = panelRepaint.Body.GetILProcessor();
        foreach (var exit in panelRepaint.Body.Instructions.Where(i => i.OpCode == OpCodes.Ret).ToArray()) {
            // Branches to the original return must also size newly assigned numbers.
            exit.OpCode = OpCodes.Ldarg_0;
            var owner = Instruction.Create(OpCodes.Ldarg_0);
            var storage = Instruction.Create(OpCodes.Ldflda, sizes);
            var sizing = Instruction.Create(OpCodes.Call, fit);
            il.InsertAfter(exit, owner);
            il.InsertAfter(owner, storage);
            il.InsertAfter(storage, sizing);
            il.InsertAfter(sizing, Instruction.Create(OpCodes.Ret));
        }
        ExpandShortBranches(panelRepaint);

        var diplomacy = game.GetType("CountryController").Methods.Single(m => m.Name.EndsWith(".OnButtonEnter"));
        var state = diplomacy.Body.Instructions.Single(i => i.Operand is MethodReference &&
            ((MethodReference)i.Operand).DeclaringType.Name == "CountryStateTooltip");
        il = diplomacy.Body.GetILProcessor();
        var following = state.Next;
        il.InsertBefore(following, Instruction.Create(OpCodes.Ldarg_1));
        il.InsertBefore(following, Instruction.Create(OpCodes.Call, group));
        ExpandShortBranches(diplomacy);
    }
}
