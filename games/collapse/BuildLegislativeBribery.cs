using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

internal static class BuildLegislativeBribery
{
    private static MethodDefinition Method(TypeDefinition type, string name, int parameters)
    {
        return type.Methods.Single(m => m.Name == name && m.Parameters.Count == parameters);
    }

    internal static void Apply(ModuleDefinition game, Action<MethodDefinition> widenBranches, StreamWriter audit)
    {
        var panel = game.GetType("LawsVotingController");
        var helper = game.GetType("LegislativeBribery");
        var menu = game.GetType("LegislativeBribeMenu");
        var opposition = game.GetType("OppositionBribery");
        PatchDailyProposal(game, panel, opposition, widenBranches, audit);
        var count = Method(panel, "CountYesDeputies", 2);
        widenBranches(count);
        var il = count.Body.GetILProcessor();
        foreach (var end in count.Body.Instructions.Where(i => i.OpCode == OpCodes.Ret).ToArray())
        {
            // Leave the original vote count below the arguments on the stack.
            end.OpCode = OpCodes.Ldarg_0;
            var gameState = Instruction.Create(OpCodes.Ldarg_1);
            var party = Instruction.Create(OpCodes.Ldarg_2);
            var add = Instruction.Create(OpCodes.Call, Method(helper, "AddPaidVotes", 4));
            il.InsertAfter(end, gameState);
            il.InsertAfter(gameState, party);
            il.InsertAfter(party, add);
            il.InsertAfter(add, Instruction.Create(OpCodes.Ret));
        }

        HookReturns(Method(panel, "Awake", 0), Method(menu, "Attach", 1), widenBranches);
        var repaintButtons = Method(panel, "RepaintButtons", 0);
        HookReturns(repaintButtons, Method(opposition, "HideRedundantVetoButton", 1), widenBranches);
        HookReturns(repaintButtons, Method(menu, "Refresh", 1), widenBranches);
        var compact = Method(menu, "CompactVotingLabels", 1);
        foreach (var repaint in panel.Methods.Where(m => m.Name == "RepaintDeputiesNeeded"))
        {
            HookReturns(repaint, compact, widenBranches);
            HookReturns(repaint, Method(menu, "Refresh", 1), widenBranches);
        }
        foreach (var repaint in panel.Methods.Where(m => m.Name == "RepaintLaws" ||
            m.Name == "RepaintSupportChanges" && m.HasParameters))
            HookReturns(repaint, compact, widenBranches);

        var refresh = Method(menu, "Refresh", 1);
        var repaintParties = Method(panel, "RepaintParties", 0);
        HookReturns(repaintParties, Method(opposition, "AfterPartyRepaint", 1), widenBranches);
        HookReturns(repaintParties, refresh, widenBranches);
        HookReturns(Method(panel, "WindowStateChanged", 0), refresh, widenBranches);
        var hypothetical = Method(panel, "RepaintHypotheticalShare", 1);
        widenBranches(hypothetical);
        il = hypothetical.Body.GetILProcessor();
        var nativeForecast = hypothetical.Body.Instructions[0];
        il.InsertBefore(nativeForecast, Instruction.Create(OpCodes.Ldarg_0));
        il.InsertBefore(nativeForecast, Instruction.Create(OpCodes.Ldarg_1));
        il.InsertBefore(nativeForecast, Instruction.Create(OpCodes.Call, Method(opposition, "PaintReservation", 2)));
        il.InsertBefore(nativeForecast, Instruction.Create(OpCodes.Brfalse, nativeForecast));
        il.InsertBefore(nativeForecast, Instruction.Create(OpCodes.Ret));

        var veto = Method(panel, "VetoedByAI", 3);
        widenBranches(veto);
        il = veto.Body.GetILProcessor();
        var nativeVeto = veto.Body.Instructions[0];
        il.InsertBefore(nativeVeto, Instruction.Create(OpCodes.Ldarg_0));
        il.InsertBefore(nativeVeto, Instruction.Create(OpCodes.Call, Method(opposition, "SkipRedundantVeto", 1)));
        il.InsertBefore(nativeVeto, Instruction.Create(OpCodes.Brfalse, nativeVeto));
        il.InsertBefore(nativeVeto, Instruction.Create(OpCodes.Ldc_I4_0));
        il.InsertBefore(nativeVeto, Instruction.Create(OpCodes.Ret));

        var result = Method(panel, "ProcessResult", 0);
        widenBranches(result);
        il = result.Body.GetILProcessor();
        var nativeResult = result.Body.Instructions[0];
        il.InsertBefore(nativeResult, Instruction.Create(OpCodes.Ldarg_0));
        il.InsertBefore(nativeResult, Instruction.Create(OpCodes.Call, Method(opposition, "BeginResult", 1)));
        var accepted = result.Body.Instructions.Single(i => i.OpCode == OpCodes.Stloc_2);
        if (result.Body.Variables[2].VariableType.MetadataType != MetadataType.Boolean ||
            !result.Body.Instructions.Any(i => i.Operand == accepted) || accepted.Previous.OpCode != OpCodes.Ldc_I4_0)
            throw new InvalidDataException("Unexpected vote acceptance calculation");
        // Both vote-threshold paths enter at this instruction with a bool on the stack.
        accepted.OpCode = OpCodes.Ldarg_0;
        var filter = Instruction.Create(OpCodes.Call, Method(opposition, "FilterAccepted", 2));
        il.InsertAfter(accepted, filter);
        il.InsertAfter(filter, Instruction.Create(OpCodes.Stloc_2));
        audit.WriteLine("{0}\t0x{1:X}\tFilterAccepted", result.FullName, accepted.Offset);
        var fit = result.Body.Instructions.Last(i => i.OpCode == OpCodes.Call &&
            ((MethodReference)i.Operand).Name == "ApplyVotingLayout");
        if (fit.Previous.OpCode != OpCodes.Ldarg_0)
            throw new InvalidDataException("Unexpected vote result layout");
        il = result.Body.GetILProcessor();
        il.InsertBefore(fit.Previous, Instruction.Create(OpCodes.Ldarg_0));
        il.InsertBefore(fit.Previous, Instruction.Create(OpCodes.Call, Method(menu, "PaintFinalResult", 1)));

        var suppress = Method(menu, "SuppressNativeHover", 2);
        foreach (string action in new[] { "OnButtonEnter", "OnButtonStay" })
        {
            var hover = Method(panel, "IButtonPressReceiver." + action, 1);
            widenBranches(hover);
            il = hover.Body.GetILProcessor();
            var start = hover.Body.Instructions[0];
            il.InsertBefore(start, Instruction.Create(OpCodes.Ldarg_0));
            il.InsertBefore(start, Instruction.Create(OpCodes.Ldarg_1));
            il.InsertBefore(start, Instruction.Create(OpCodes.Call, suppress));
            il.InsertBefore(start, Instruction.Create(OpCodes.Brfalse, start));
            il.InsertBefore(start, Instruction.Create(OpCodes.Ret));
        }

        var down = Method(panel, "IButtonPressReceiver.OnButtonDown", 1);
        var chargeAt = down.Body.Instructions.Single(i => i.Offset == 0xd9);
        if (chargeAt.OpCode != OpCodes.Ldc_I4_0 || chargeAt.Next.OpCode != OpCodes.Stsfld ||
            ((FieldReference)chargeAt.Next.Operand).Name != "has_offered" ||
            chargeAt.Previous.OpCode != OpCodes.Ret)
            throw new InvalidDataException("Unexpected voting submission");
        widenBranches(down);
        il = down.Body.GetILProcessor();
        var entry = down.Body.Instructions[0];
        il.InsertBefore(entry, Instruction.Create(OpCodes.Ldarg_0));
        il.InsertBefore(entry, Instruction.Create(OpCodes.Ldarg_1));
        il.InsertBefore(entry, Instruction.Create(OpCodes.Call, Method(helper, "BeforeButton", 2)));
        il.InsertBefore(entry, Instruction.Create(OpCodes.Brtrue, entry));
        il.InsertBefore(entry, Instruction.Create(OpCodes.Ret));

        chargeAt.OpCode = OpCodes.Ldarg_0;
        var pay = Instruction.Create(OpCodes.Call, Method(helper, "PayForSubmission", 1));
        var proceed = Instruction.Create(OpCodes.Ldc_I4_0);
        var allow = Instruction.Create(OpCodes.Brtrue, proceed);
        var stop = Instruction.Create(OpCodes.Ret);
        il.InsertAfter(chargeAt, pay);
        il.InsertAfter(pay, allow);
        il.InsertAfter(allow, stop);
        il.InsertAfter(stop, proceed);
        audit.WriteLine("{0}\t0x{1:X}\tPayForSubmission", down.FullName, chargeAt.Offset);
    }

    private static void PatchDailyProposal(ModuleDefinition game, TypeDefinition panel, TypeDefinition opposition,
        Action<MethodDefinition> widenBranches, StreamWriter audit)
    {
        var day = Method(game.GetType("TimeManager"), "DayChanged", 0);
        var interim = Method(game.GetType("GameUtils"), "IsInterimParliament", 1);
        var propose = Method(panel, "AIPropose", 3);
        var checkInterim = day.Body.Instructions.Single(i => i.OpCode == OpCodes.Call &&
            ((MethodReference)i.Operand).FullName == interim.FullName).Next;
        var submit = day.Body.Instructions.Single(i => i.OpCode == OpCodes.Call &&
            ((MethodReference)i.Operand).FullName == propose.FullName);
        var done = submit.Next;
        widenBranches(day);
        if (checkInterim.OpCode != OpCodes.Brtrue || checkInterim.Operand != done || done.OpCode != OpCodes.Ret ||
            day.Body.Variables[0].VariableType.FullName != "GameState")
            throw new InvalidDataException("Unexpected daily parliament proposal");

        // The day and party rotation have already been advanced. Skip choosing a bill
        // on this turn while leaving story-driven voting scene transitions intact.
        var selectBill = checkInterim.Next;
        var il = day.Body.GetILProcessor();
        il.InsertBefore(selectBill, Instruction.Create(OpCodes.Ldloc_0));
        il.InsertBefore(selectBill, Instruction.Create(OpCodes.Call, Method(opposition, "BlockDailyProposal", 1)));
        il.InsertBefore(selectBill, Instruction.Create(OpCodes.Brtrue, done));
        audit.WriteLine("{0}\t0x{1:X}\tBlockDailyProposal", day.FullName, selectBill.Offset);
    }

    private static void HookReturns(MethodDefinition method, MethodDefinition helper, Action<MethodDefinition> widenBranches)
    {
        widenBranches(method);
        var il = method.Body.GetILProcessor();
        foreach (var end in method.Body.Instructions.Where(i => i.OpCode == OpCodes.Ret).ToArray())
        {
            end.OpCode = OpCodes.Ldarg_0;
            var call = Instruction.Create(OpCodes.Call, helper);
            il.InsertAfter(end, call);
            il.InsertAfter(call, Instruction.Create(OpCodes.Ret));
        }
    }
}
