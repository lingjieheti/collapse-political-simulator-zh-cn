using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

static partial class BuildSaveNameLayout
{
    static void PatchMapPanelTooltip(ModuleDefinition game, TypeDefinition source, TypeDefinition helpers)
    {
        var preview = game.GetType("RegionWindowController").Methods.Single(m => m.Name == "ClickEffectsSuffix");
        var instructions = preview.Body.Instructions;
        foreach (var name in new[] { "RegionGainHundredths", "RegionGain", "RegionNumber", "RegionSigned", "RegionBoundedChange",
                                     "RegionCoalitionPreview", "RegionLocalAction", "RegionFactionSettlement", "RegionProjectMonth" })
            CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == name));
        var settlement = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "RegionSettlementPreview"));
        var course = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "SaletianCoursePreview"));
        var entry = instructions[0];
        var ilPreview = preview.Body.GetILProcessor();
        var native = Instruction.Create(OpCodes.Pop);
        ilPreview.InsertBefore(entry, Instruction.Create(OpCodes.Ldarg_0));
        ilPreview.InsertBefore(entry, Instruction.Create(OpCodes.Ldarg_1));
        ilPreview.InsertBefore(entry, Instruction.Create(OpCodes.Ldarg_0));
        ilPreview.InsertBefore(entry, Instruction.Create(OpCodes.Ldfld, preview.DeclaringType.Fields.Single(f => f.Name == "displayed_buildings_select")));
        ilPreview.InsertBefore(entry, Instruction.Create(OpCodes.Call, settlement));
        ilPreview.InsertBefore(entry, Instruction.Create(OpCodes.Dup));
        ilPreview.InsertBefore(entry, Instruction.Create(OpCodes.Brfalse, native));
        ilPreview.InsertBefore(entry, Instruction.Create(OpCodes.Ret));
        ilPreview.InsertBefore(entry, native);
        var fallback = Instruction.Create(OpCodes.Pop);
        ilPreview.InsertBefore(entry, Instruction.Create(OpCodes.Ldarg_1));
        ilPreview.InsertBefore(entry, Instruction.Create(OpCodes.Call, course));
        ilPreview.InsertBefore(entry, Instruction.Create(OpCodes.Dup));
        ilPreview.InsertBefore(entry, Instruction.Create(OpCodes.Brfalse, fallback));
        ilPreview.InsertBefore(entry, Instruction.Create(OpCodes.Ret));
        ilPreview.InsertBefore(entry, fallback);
        // The direct spending actions use whole units for both local statistics,
        // whereas national party money and coalition costs use tenths.
        var localStats = instructions.Where(i => i.OpCode == OpCodes.Ldc_I4 &&
            (Equals(i.Operand, 2733) || Equals(i.Operand, 2734)) &&
            i.Next.OpCode == OpCodes.Ldelem_Ref && i.Next.Next.Next.OpCode == OpCodes.Ldc_I4_1 &&
            i.Next.Next.Next.Next.Next.Next.OpCode == OpCodes.Call).ToArray();
        if (localStats.Length != 6) throw new System.InvalidOperationException("Unknown regional action scales.");
        foreach (var label in localStats) label.Next.Next.Next.OpCode = OpCodes.Ldc_I4_0;
        // The district card numbers policies 1 through 6. Only change the
        // displayed argument. The monthly effect switch still needs its zero-based index.
        var policyNumber = instructions.Single(i => i.OpCode == OpCodes.Ldc_I4 && Equals(i.Operand, 2721)).Next.Next.Next;
        if (policyNumber.OpCode != OpCodes.Box || ((TypeReference)policyNumber.Operand).MetadataType != MetadataType.Int32)
            throw new System.InvalidOperationException("Unknown regional policy display.");
        ilPreview.InsertBefore(policyNumber, Instruction.Create(OpCodes.Ldc_I4_1));
        ilPreview.InsertBefore(policyNumber, Instruction.Create(OpCodes.Add));
        var fixedValue = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "AddRegionDisplayValue"));
        var authored = instructions.Where(i => i.OpCode == OpCodes.Ldstr &&
            (Equals(i.Operand, "+1%") || Equals(i.Operand, "+0.8"))).ToArray();
        if (authored.Length != 3) throw new System.InvalidOperationException("Unknown regional effect values.");
        foreach (var value in authored) {
            var call = value.Next;
            if (call.OpCode != OpCodes.Call || !((MethodReference)call.Operand).Name.Contains("g__Add|"))
                throw new System.InvalidOperationException("Unknown regional effect formatter.");
            call.Operand = fixedValue;
        }
        // MinistryController displays its treasury in whole units. Each project
        // deducts 500 from that same field. Other statistics use fixed-point tenths.
        var cost = instructions.Single(i => i.OpCode == OpCodes.Ldc_I4 && Equals(i.Operand, -500)
            && Equals(i.Previous.Previous.Operand, 2746));
        if (cost.Next.OpCode != OpCodes.Ldc_I4_1) throw new System.InvalidOperationException("Unknown project budget scale.");
        cost.Next.OpCode = OpCodes.Ldc_I4_0;
        instructions.Single(i => Equals(i.Operand, "\n────────────────\n")).Operand = "\n\n";
        foreach (var name in new[] { "panelTipSource", "panelTipScene", "panelTipFrame", "panelLineWidth", "originalPanelScale", "scaledPanelTip", "panelTipControls", "panelTipCount" }) {
            var field = source.Fields.Single(f => f.Name == name);
            helpers.Fields.Add(new FieldDefinition(name, field.Attributes, ImportType(game, field.FieldType)));
        }
        foreach (var name in new[] { "PanelTipRect", "PanelTipOverlap", "CachePanelButtons", "PanelTipCost", "DistinctPanelCoordinates", "PanelTipSlot", "MeasuredPanelTip", "LargestPanelTipScale", "RenderPanelTip" })
            CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == name));
        var anchor = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "AnchorPanelTip"));
        var leave = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "LeavePanelTip"));
        var place = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "PositionPanelTip"));
        foreach (var type in new[] { "SimpleSceneScwitch2", "GenericButtonPressScript", "TimeButton", "Test", "MapButtonScript", "SimpleTooltipHover", "FlagDisplayHover", "MembershipBadgeHover", "ShowHideScript2" }) {
            foreach (var method in game.GetType(type).Methods.Where(m => m.HasBody && (m.Name == "OnMouseEnter" ||
                         m.Name == "OnMouseDown" || m.Name == "OnMouseExit"))) {
                var first = method.Body.Instructions[0];
                var il = method.Body.GetILProcessor();
                il.InsertBefore(first, Instruction.Create(OpCodes.Ldarg_0));
                il.InsertBefore(first, Instruction.Create(OpCodes.Call, method.Name == "OnMouseExit" ? leave : anchor));
            }
        }
        // Newspaper explanations call DrawTooltipContents directly. The ordinary
        // Show wrapper owns this separate post-draw placement for panel controls.
        var restore = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "RestorePanelTipScale"));
        var popup = game.GetType("PopUpWindowManager");
        foreach (var method in popup.Methods.Where(m => m.Name == "Hide" || m.Name == "DrawTooltipContents"))
            method.Body.GetILProcessor().InsertBefore(method.Body.Instructions[0], Instruction.Create(OpCodes.Call, restore));
        var show = game.GetType("PopUpWindowManager").Methods.Single(m => m.Name == "Show" && m.Parameters.Count == 1
            && m.Parameters[0].ParameterType.MetadataType == MetadataType.String);
        var draw = show.Body.Instructions.Single(i => i.Operand is MethodReference && ((MethodReference)i.Operand).Name == "DrawTooltipContents");
        var nativeDraw = popup.Methods.Single(m => m.Name == "DrawTooltipContents");
        var redraw = helpers.Methods.Single(m => m.Name == "RenderPanelTip");
        redraw.Body.Instructions.Single(i => i.Operand == show).Operand = nativeDraw;
        var wrap = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "WrapPanelTip"));
        CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "PanelNumberStart"));
        CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "PanelPlaceNameStart"));
        var wrapNumbers = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "WrapPanelNumbers"));
        var nativeWrap = nativeDraw.Body.Instructions.Single(i => i.Operand is MethodReference &&
            ((MethodReference)i.Operand).DeclaringType.Name == "MessageManager" &&
            ((MethodReference)i.Operand).Name == "Perenos" && ((MethodReference)i.Operand).Parameters.Count == 6);
        nativeWrap.Operand = wrapNumbers;
        var requestGlyphs = nativeDraw.Body.Instructions.Single(i => i.Operand is MethodReference && ((MethodReference)i.Operand).Name == "RequestCharactersInTexture");
        nativeDraw.Body.GetILProcessor().InsertBefore(requestGlyphs, Instruction.Create(OpCodes.Ldarg_0));
        nativeDraw.Body.GetILProcessor().InsertBefore(requestGlyphs, Instruction.Create(OpCodes.Call, wrap));
        ExpandShortBranches(nativeDraw);
        var caller = show.Body.GetILProcessor();
        var load = Instruction.Create(OpCodes.Ldarg_0);
        caller.InsertAfter(draw, load);
        var text = Instruction.Create(OpCodes.Ldarg_1);
        caller.InsertAfter(load, text);
        caller.InsertAfter(text, Instruction.Create(OpCodes.Call, place));
    }
}
