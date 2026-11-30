using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

internal static class BuildMinistryFunding
{
    internal static void CorrectAutoFundingIcon(ModuleDefinition game, StreamWriter audit)
    {
        var repaint = game.GetType("MinistryController").Methods.Single(method => method.Name == "Repaint");
        var instructions = repaint.Body.Instructions;
        int enabled = instructions.IndexOf(instructions.Single(op => op.OpCode == OpCodes.Ldstr && (string)op.Operand == "✘"));
        int disabled = instructions.IndexOf(instructions.Single(op => op.OpCode == OpCodes.Ldstr && (string)op.Operand == "✓"));
        if (enabled < 9 || disabled != enabled + 7 || disabled + 2 >= instructions.Count ||
            !TextAssignment(instructions, enabled) || !TextAssignment(instructions, disabled) ||
            !Member(instructions[enabled - 9], OpCodes.Ldfld, "Minister", "data") ||
            instructions[enabled - 8].OpCode != OpCodes.Ldc_I4_0 ||
            !Member(instructions[enabled - 7], OpCodes.Callvirt, "IntArray", "get_Item") ||
            instructions[enabled - 6].OpCode != OpCodes.Ldc_I4_0 ||
            instructions[enabled - 5].OpCode != OpCodes.Ble ||
            instructions[enabled - 5].Operand != instructions[disabled - 4] ||
            instructions[enabled + 2].OpCode != OpCodes.Br ||
            instructions[enabled + 2].Operand != instructions[disabled + 2])
        {
            throw new InvalidDataException("Unexpected ministry autofunding indicator in " + repaint.FullName);
        }

        instructions[enabled].Operand = "✓";
        instructions[disabled].Operand = "✘";
        audit.WriteLine("{0}\t0x{1:X}\tAutoFundingEnabledIcon", repaint.FullName, instructions[enabled].Offset);
        audit.WriteLine("{0}\t0x{1:X}\tAutoFundingDisabledIcon", repaint.FullName, instructions[disabled].Offset);
    }

    internal static void LabelBudgetProjection(ModuleDefinition game, StreamWriter audit)
    {
        var hover = game.GetType("MinistryController").Methods.Single(method => method.Name == "IButtonPressReceiver.OnButtonEnter");
        var literal = hover.Body.Instructions.Single(op => op.OpCode == OpCodes.Ldstr && (string)op.Operand == "{0}% ({1}/{2})");
        var guard = literal.Previous;
        if (guard.OpCode != OpCodes.Blt_S || guard.Previous.OpCode != OpCodes.Ldc_I4_0 ||
            !Member(guard.Previous.Previous, OpCodes.Ldfld, "MinistryController", "selected_ministry"))
        {
            throw new InvalidDataException("Unexpected ministry budget estimate in " + hover.FullName);
        }

        var displayLiteral = game.GetType("SaveNameLayout").Methods.Single(method => method.Name == "DisplayLiteral");
        var il = hover.Body.GetILProcessor();
        var chinese = Instruction.Create(OpCodes.Ldstr, "{0}%（按占比估算 {1}／{2}）");
        il.InsertAfter(literal, chinese);
        il.InsertAfter(chinese, Instruction.Create(OpCodes.Call, displayLiteral));
        audit.WriteLine("{0}\t0x{1:X}\tLabelBudgetProjection", hover.FullName, literal.Offset);
    }

    private static bool TextAssignment(Mono.Collections.Generic.Collection<Instruction> instructions, int at)
    {
        return instructions[at - 4].OpCode == OpCodes.Ldarg_0 &&
            Member(instructions[at - 3], OpCodes.Ldfld, "MinistryController", "info_text") &&
            instructions[at - 2].OpCode == OpCodes.Ldc_I4_4 &&
            instructions[at - 1].OpCode == OpCodes.Ldelem_Ref &&
            Member(instructions[at + 1], OpCodes.Callvirt, "UnityEngine.TextMesh", "set_text");
    }

    private static bool Member(Instruction instruction, OpCode opcode, string type, string name)
    {
        var member = instruction.Operand as MemberReference;
        return instruction.OpCode == opcode && member != null &&
            member.DeclaringType.FullName == type && member.Name == name;
    }
}
