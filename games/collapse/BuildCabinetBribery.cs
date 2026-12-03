using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

internal static class BuildCabinetBribery
{
    internal static void Apply(ModuleDefinition game, Action<MethodDefinition> widenBranches)
    {
        var controller = game.GetType("MinistrySelectController");
        var helper = game.GetType("CabinetBribery");
        var preview = Method(controller, "RepaintCoalition");
        var confirm = Method(controller, "OnFormButtonCoalition");
        widenBranches(preview);
        widenBranches(confirm);

        var previewCount = NativeCall(preview, "CountSupportingDeputies");
        var confirmedCount = NativeCall(confirm, "CountSupportingDeputies");
        var support = StoredLocal(preview, previewCount.Next);
        var cohesion = StoredLocal(preview, NativeCall(preview, "Cohesion").Next);
        var addVotes = Method(helper, "WithReservedVotes");
        After(preview.Body.GetILProcessor(), previewCount, Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, addVotes));
        After(confirm.Body.GetILProcessor(), confirmedCount, Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, addVotes));

        var exit = preview.Body.Instructions.Single(i => i.OpCode == OpCodes.Ret);
        exit.OpCode = OpCodes.Ldarg_0;
        After(preview.Body.GetILProcessor(), exit, Instruction.Create(OpCodes.Ldloc, support),
            Instruction.Create(OpCodes.Ldloc, cohesion), Instruction.Create(OpCodes.Call, Method(helper, "Refresh")),
            Instruction.Create(OpCodes.Ret));

        After(confirm.Body.GetILProcessor(), NativeCall(confirm, "ApplyFormation"),
            Instruction.Create(OpCodes.Ldarg_0), Instruction.Create(OpCodes.Call, Method(helper, "ChargeAfterFormation")));
        var confirmIl = confirm.Body.GetILProcessor();
        var refreshAttempt = Method(helper, "RefreshAfterAttempt");
        foreach (var end in confirm.Body.Instructions.Where(i => i.OpCode == OpCodes.Ret).ToArray())
        {
            end.OpCode = OpCodes.Ldarg_0;
            After(confirmIl, end, Instruction.Create(OpCodes.Call, refreshAttempt), Instruction.Create(OpCodes.Ret));
        }
        AtEntry(Method(controller, "RecalcCoalitionWillingness"), Method(helper, "ClearReservation"));
        AtEntry(Method(controller, "EnterStage1AfterCoalition"), Method(helper, "CloseNegotiation"));
        AtEntry(Method(controller, "EnterCrisis"), Method(helper, "CloseNegotiation"));
    }

    private static MethodDefinition Method(TypeDefinition type, string name)
    {
        return type.Methods.Single(m => m.Name == name);
    }

    private static Instruction NativeCall(MethodDefinition method, string name)
    {
        return method.Body.Instructions.Single(i => i.OpCode == OpCodes.Call &&
            ((MethodReference)i.Operand).DeclaringType.FullName == "CoalitionFormationLogic" &&
            ((MethodReference)i.Operand).Name == name);
    }

    private static VariableDefinition StoredLocal(MethodDefinition method, Instruction instruction)
    {
        switch (instruction.OpCode.Code)
        {
            case Code.Stloc_S:
            case Code.Stloc: return (VariableDefinition)instruction.Operand;
            case Code.Stloc_0: return method.Body.Variables[0];
            case Code.Stloc_1: return method.Body.Variables[1];
            case Code.Stloc_2: return method.Body.Variables[2];
            case Code.Stloc_3: return method.Body.Variables[3];
            default: throw new InvalidDataException("Expected a local cabinet calculation in " + method.Name);
        }
    }

    private static void After(ILProcessor il, Instruction point, params Instruction[] instructions)
    {
        foreach (var instruction in instructions)
        {
            il.InsertAfter(point, instruction);
            point = instruction;
        }
    }

    private static void AtEntry(MethodDefinition method, MethodDefinition helper)
    {
        var il = method.Body.GetILProcessor();
        var first = method.Body.Instructions[0];
        il.InsertBefore(first, Instruction.Create(OpCodes.Ldarg_0));
        il.InsertBefore(first, Instruction.Create(OpCodes.Call, helper));
    }
}
