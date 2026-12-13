using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

internal static class BuildMediaBan
{
    private static bool IsField(Instruction instruction, string name)
    {
        var field = instruction.Operand as FieldReference;
        return instruction.OpCode == OpCodes.Ldfld && field != null && field.FullName == name;
    }

    private static bool IsAiQueue(Instruction instruction)
    {
        return instruction.OpCode == OpCodes.Ldc_I4 && (int)instruction.Operand == 404 &&
            IsField(instruction.Previous, "System.Int32[] GameState::somethings");
    }

    internal static void Apply(ModuleDefinition game, Action<MethodDefinition> widen)
    {
        var target = game.GetType("MediaBanTarget");
        var encode = target.Methods.Single(m => m.Name == "Encode");
        var consume = target.Methods.Single(m => m.Name == "Consume");
        var ai = game.GetType("GameUtils").Methods.Single(m => m.Name == "MinisterAIChanges");
        var writers = ai.Body.Instructions.Where(IsAiQueue).ToArray();
        if (writers.Length != 2 || writers[0].Next.OpCode != OpCodes.Ldloc_S ||
            writers[0].Next.Next.OpCode != OpCodes.Stelem_I4 || writers[1].Next.OpCode != OpCodes.Ldarg_0 ||
            !IsField(writers[1].Next.Next, "Party GameState::party") || writers[1].Next.Next.Next.OpCode != OpCodes.Stelem_I4)
            throw new InvalidDataException("Unexpected AI education ministry media ban target writers");
        widen(ai);
        var il = ai.Body.GetILProcessor();
        il.InsertBefore(writers[0].Next.Next, il.Create(OpCodes.Call, encode));
        il.InsertBefore(writers[1].Next.Next.Next, il.Create(OpCodes.Call, encode));

        // Replace just the AI branch's clear-queue-and-select-player sequence.
        // Event 465 also accepts target 403 from a player's explicit choice.
        var events = game.GetType("EventsScript").Methods.Single(m => m.Name == "GetEventText");
        var key = events.Body.Instructions.Single(IsAiQueue);
        var end = key.Next.Next.Next.Next;
        if (key.Previous.Previous.OpCode != OpCodes.Ldarg_0 || key.Next.OpCode != OpCodes.Ldc_I4_0 ||
            key.Next.Next.OpCode != OpCodes.Stelem_I4 || key.Next.Next.Next.OpCode != OpCodes.Ldarg_0 ||
            !IsField(end, "Party GameState::party") || end.Next.OpCode != OpCodes.Stloc)
            throw new InvalidDataException("Unexpected event 465 media ban recipient");
        var call = key.Previous;
        call.OpCode = OpCodes.Call;
        call.Operand = consume;
        for (var at = key; at != end.Next; at = at.Next)
        {
            at.OpCode = OpCodes.Nop;
            at.Operand = null;
        }
    }
}
