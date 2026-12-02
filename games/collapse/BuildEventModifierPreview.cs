using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

static partial class BuildSaveNameLayout
{
    static void PatchEventModifierPreview(ModuleDefinition game, TypeDefinition source, TypeDefinition helpers)
    {
        var language = game.GetType("LanguageManager");
        var name = language.Methods.Single(m => m.Name == "GetModificatorName");
        var proposal = CopyFormatter(game, language, name);
        proposal.Name = "GetProposedModifierName";
        proposal.Parameters.Add(new ParameterDefinition("proposed", ParameterAttributes.None, game.TypeSystem.Int32));
        var value = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "PreviewModifierValue"));
        var reads = proposal.Body.Instructions.Where(i => i.OpCode == OpCodes.Ldfld &&
            ((FieldReference)i.Operand).FullName == "System.Int32[] GameState::modifies").ToArray();
        if (reads.Length < 30) throw new InvalidDataException("Unexpected modifier-name lookup");
        var il = proposal.Body.GetILProcessor();
        foreach (var read in reads) {
            var index = read.Next.Next;
            if (index.OpCode != OpCodes.Ldelem_I4) throw new InvalidDataException("Unexpected modifier index");
            il.InsertBefore(index, Instruction.Create(OpCodes.Ldarg_1));
            il.InsertBefore(index, Instruction.Create(OpCodes.Ldarg_2));
            index.OpCode = OpCodes.Call;
            index.Operand = value;
        }
        ExpandShortBranches(proposal);
        var getName = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "PreviewModifierName"));
        var invoke = getName.Body.Instructions.Single(i => i.Operand == name);
        getName.Body.GetILProcessor().InsertBefore(invoke, Instruction.Create(OpCodes.Ldarg_2));
        invoke.Operand = proposal;

        var desc = language.Methods.Single(m => m.Name == "GetModificatorDesc");
        var tier = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "IndustryDisplayTier"));
        var divisions = desc.Body.Instructions.Where(i => i.OpCode == OpCodes.Ldc_I4 &&
            (int)i.Operand == 2000 && i.Next.OpCode == OpCodes.Div).ToArray();
        if (divisions.Length != 3) throw new InvalidDataException("Industry tier formulas changed");
        foreach (var denominator in divisions)
            desc.Body.GetILProcessor().InsertAfter(denominator.Next, Instruction.Create(OpCodes.Call, tier));
        var visible = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "ShowRegionalEcology"));
        var filter = game.GetType("StatisticModificatorsController").Methods.Single(m => m.Name == "NeedToShow");
        var stockMembership = filter.Body.Instructions.Single(i => i.Operand is MethodReference &&
            ((MethodReference)i.Operand).FullName == "System.Boolean ModifierRegistry::InSection(System.Int32,System.Int32)");
        var returnMembership = stockMembership.Next;
        if (returnMembership.OpCode != OpCodes.Ret) throw new InvalidDataException("Modifier section filter changed");
        var filterIl = filter.Body.GetILProcessor();
        filterIl.InsertBefore(returnMembership, Instruction.Create(OpCodes.Ldarg_1));
        filterIl.InsertBefore(returnMembership, Instruction.Create(OpCodes.Ldarg_2));
        filterIl.InsertBefore(returnMembership, Instruction.Create(OpCodes.Call, visible));
        CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "EcologyEffectValue"));
        var ecology = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "EcologyDescription"));
        var state = desc.Body.Variables.Single(v => v.VariableType.FullName == "GameState");
        var modifies = game.GetType("GameState").Fields.Single(f => f.Name == "modifies");
        var anchors = desc.Body.Instructions.Where(i => i.OpCode == OpCodes.Ldc_I4 &&
            ((int)i.Operand == 1630 || (int)i.Operand == 1631)).ToArray();
        if (anchors.Length != 2) throw new InvalidDataException("Regional ecology templates changed");
        foreach (var anchor in anchors) {
            var call = anchor;
            while (call != null && call.OpCode != OpCodes.Call) call = call.Next;
            if (call == null || ((MethodReference)call.Operand).FullName !=
                "System.String System.String::Format(System.String,System.Object[])" || call.Next.OpCode != OpCodes.Ret)
                throw new InvalidDataException("Regional ecology formatter changed");
            var insert = desc.Body.GetILProcessor();
            insert.InsertBefore(call, Instruction.Create(OpCodes.Ldloc, state));
            insert.InsertBefore(call, Instruction.Create(OpCodes.Ldfld, modifies));
            insert.InsertBefore(call, Instruction.Create(OpCodes.Ldarg_1));
            call.Operand = ecology;
        }
        ExpandShortBranches(desc);
        var projected = CopyFormatter(game, language, desc);
        projected.Name = "GetProposedModifierDescription";
        projected.Parameters.Add(new ParameterDefinition("projected", ParameterAttributes.None,
            new ArrayType(game.TypeSystem.Int32)));
        il = projected.Body.GetILProcessor();
        foreach (var read in projected.Body.Instructions.Where(i => i.OpCode == OpCodes.Ldfld &&
                 ((FieldReference)i.Operand).FullName == "System.Int32[] GameState::modifies").ToArray()) {
            read.OpCode = OpCodes.Pop;
            read.Operand = null;
            il.InsertAfter(read, Instruction.Create(OpCodes.Ldarg_2));
        }
        // The index only describes stock events. Looking up a preview must
        // never invoke a mod's arbitrary Lua callback.
        foreach (var format in new[] { proposal, projected }) {
            var lookup = format.Body.Instructions.Single(i => i.Operand is MethodReference &&
                ((MethodReference)i.Operand).Name == "ModModifiesText");
            var insert = format.Body.GetILProcessor();
            lookup.OpCode = OpCodes.Pop;
            lookup.Operand = null;
            var discard = Instruction.Create(OpCodes.Pop);
            insert.InsertAfter(lookup, discard);
            insert.InsertAfter(discard, Instruction.Create(OpCodes.Ldc_I4_M1));
            ExpandShortBranches(format);
        }
        var getDesc = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "ProjectedDescription"));
        invoke = getDesc.Body.Instructions.Single(i => i.Operand == desc);
        getDesc.Body.GetILProcessor().InsertBefore(invoke, Instruction.Create(OpCodes.Ldarg_2));
        invoke.Operand = projected;
        foreach (string method in new[] { "ReformDescription", "ModifierHeading", "SpecificModifierName",
                                         "BriefModifierDescription", "EventModifierRow" })
            CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == method));
        CopySaveProcedure(game, source, helpers, "ModifierEffectLine");
        var hints = CopySaveProcedure(game, source, helpers, "FillEventModifierHints");
        var caption = CopyFormatter(game, helpers, source.Methods.Single(m => m.Name == "LockedReformCaption"));
        foreach (var panel in new[] { game.GetType("EventController"), game.GetType("DialogEventController") }) {
            var repaint = panel.Methods.Single(m => m.Name == "RepaintAll");
            // Only the stock negative-caption lookup is replaced. Other
            // languages, Lua text, input, and the disabled collider keep their paths.
            var field = repaint.Body.Instructions.Single(i => i.Operand is FieldReference &&
                ((FieldReference)i.Operand).Name == "event_text" && i.Next.Next.Operand is FieldReference &&
                ((FieldReference)i.Next.Next.Operand).Name == "answers" && i.Next.Next.Next.Next.Next.OpCode == OpCodes.Ldc_I4_M1);
            var option = field.Next.Next.Next;
            var element = option.Next.Next.Next.Next;
            if (option.Operand as VariableDefinition == null || element.OpCode != OpCodes.Ldelem_Ref)
                throw new InvalidDataException("Unexpected locked-caption array access in " + panel.Name);
            var render = repaint.Body.GetILProcessor();
            render.InsertBefore(element, Instruction.Create(OpCodes.Ldarg_0));
            render.InsertBefore(element, Instruction.Create(OpCodes.Ldfld, panel.Fields.Single(f => f.Name == "now_event")));
            render.InsertBefore(element, Instruction.Create(OpCodes.Ldloc, (VariableDefinition)option.Operand));
            render.InsertBefore(element, Instruction.Create(OpCodes.Ldarg_0));
            render.InsertBefore(element, Instruction.Create(OpCodes.Ldfld, panel.Fields.Single(f => f.Name == "opis")));
            element.OpCode = OpCodes.Call;
            element.Operand = caption;
            ExpandShortBranches(repaint);
        }
        var get = game.GetType("EventsScript").Methods.Single(m => m.Name == "GetEventAnswers");
        var returns = get.Body.Instructions.Where(i => i.OpCode == OpCodes.Ret).ToArray();
        var lua = get.Body.Instructions.Single(i => i.Operand is MethodReference &&
            ((MethodReference)i.Operand).Name == "ModGetAnsw");
        if (returns.Length != 462 || returns[0].Offset < lua.Offset ||
            returns[0].Previous.OpCode != OpCodes.Blt_S || returns[0].Next.OpCode != OpCodes.Ldarg_1)
            throw new InvalidDataException("The native/Lua answer dispatcher changed");
        // The first return belongs to Lua-defined answers, which have their
        // own consequences. All stock, late-story and mystical paths merge here.
        il = get.Body.GetILProcessor();
        var end = Instruction.Create(OpCodes.Ldarg_0);
        il.Append(end);
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Ldarg_2);
        il.Emit(OpCodes.Ldind_Ref);
        il.Emit(OpCodes.Ldarg_3);
        il.Emit(OpCodes.Ldind_Ref);
        il.Emit(OpCodes.Call, hints);
        il.Emit(OpCodes.Ret);
        foreach (var ret in returns.Skip(1)) {
            ret.OpCode = OpCodes.Br;
            ret.Operand = end;
        }
        ExpandShortBranches(get);
    }
}
