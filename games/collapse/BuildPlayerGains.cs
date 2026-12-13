using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

internal static class BuildPlayerGains
{
    private const string SettlementType = "PlayerGainSettlement";
    private const string SettingsType = "PlayerGainSettings";
    private const string MediaBanType = "MediaBanTarget";
    private const string MenuType = "PlayerGainMenu";
    private const string FundingType = "MinistryFunding";
    private const string BriberyType = "LegislativeBribery";
    private const string BribeMenuType = "LegislativeBribeMenu";
    private const string CabinetBriberyType = "CabinetBribery";
    private const string OppositionBriberyType = "OppositionBribery";
    private const string LegislationSettingsType = "PartyLegislationSettings";
    private const string CabinetPortfolioType = "CabinetPortfolioBribery";
    private const string CabinetPortfolioMenuType = "CabinetPortfolioBribeMenu";

    private static bool IsHelper(string name)
    {
        return name == MediaBanType || name == SettlementType || name == SettingsType || name == MenuType || name == FundingType ||
            name == BriberyType || name == BribeMenuType || name == CabinetBriberyType ||
            name == OppositionBriberyType || name == LegislationSettingsType ||
            name == CabinetPortfolioType || name == CabinetPortfolioMenuType;
    }

    private static TypeReference ImportType(ModuleDefinition game, TypeReference type)
    {
        var array = type as ArrayType;
        if (array != null) return new ArrayType(ImportType(game, array.ElementType));
        var reference = type as ByReferenceType;
        if (reference != null) return new ByReferenceType(ImportType(game, reference.ElementType));
        return IsHelper(type.FullName) || type.Scope.Name == game.Assembly.Name.Name
            ? game.GetType(type.FullName) : game.ImportReference(type);
    }

    private static object ImportOperand(ModuleDefinition game, object value)
    {
        var field = value as FieldReference;
        if (field != null)
            return IsHelper(field.DeclaringType.FullName) || field.DeclaringType.Scope.Name == game.Assembly.Name.Name
                ? game.GetType(field.DeclaringType.FullName).Fields.Single(f => f.FullName == field.FullName)
                : game.ImportReference(field);

        var method = value as MethodReference;
        if (method != null)
            return IsHelper(method.DeclaringType.FullName) || method.DeclaringType.Scope.Name == game.Assembly.Name.Name
                ? game.GetType(method.DeclaringType.FullName).Methods.Single(m => m.FullName == method.FullName)
                : game.ImportReference(method);

        var type = value as TypeReference;
        return type == null ? value : ImportType(game, type);
    }

    private static void ImportHelpers(ModuleDefinition game, TypeDefinition[] sources)
    {
        foreach (var source in sources)
            game.Types.Add(new TypeDefinition("", source.Name, source.Attributes, game.TypeSystem.Object));
        foreach (var source in sources)
            DeclareMembers(game, source, game.GetType(source.FullName));
        foreach (var source in sources)
            CopyMethodBodies(game, source, game.GetType(source.FullName));
    }

    private static void DeclareMembers(ModuleDefinition game, TypeDefinition source, TypeDefinition target)
    {
        foreach (var field in source.Fields)
        {
            var copy = new FieldDefinition(field.Name, field.Attributes, ImportType(game, field.FieldType));
            if (field.HasConstant) copy.Constant = field.Constant;
            target.Fields.Add(copy);
        }
        foreach (var method in source.Methods)
        {
            var copy = new MethodDefinition(method.Name, method.Attributes, ImportType(game, method.ReturnType));
            foreach (var parameter in method.Parameters)
                copy.Parameters.Add(new ParameterDefinition(parameter.Name, parameter.Attributes,
                    ImportType(game, parameter.ParameterType)));
            target.Methods.Add(copy);
        }
        foreach (var property in source.Properties)
        {
            var copy = new PropertyDefinition(property.Name, property.Attributes, ImportType(game, property.PropertyType));
            if (property.GetMethod != null) copy.GetMethod = target.Methods.Single(m => m.Name == property.GetMethod.Name);
            if (property.SetMethod != null) copy.SetMethod = target.Methods.Single(m => m.Name == property.SetMethod.Name);
            target.Properties.Add(copy);
        }
    }

    private static void CopyMethodBodies(ModuleDefinition game, TypeDefinition source, TypeDefinition target)
    {
        for (int i = 0; i < source.Methods.Count; i++)
        {
            var original = source.Methods[i];
            var copy = target.Methods[i];
            copy.Body.InitLocals = original.Body.InitLocals;
            copy.Body.MaxStackSize = original.Body.MaxStackSize;
            foreach (var variable in original.Body.Variables)
                copy.Body.Variables.Add(new VariableDefinition(ImportType(game, variable.VariableType)));

            var map = new Dictionary<Instruction, Instruction>();
            foreach (var instruction in original.Body.Instructions)
            {
                var next = Instruction.Create(OpCodes.Nop);
                next.OpCode = instruction.OpCode;
                copy.Body.Instructions.Add(next);
                map.Add(instruction, next);
            }
            foreach (var instruction in original.Body.Instructions)
            {
                var jump = instruction.Operand as Instruction;
                var jumps = instruction.Operand as Instruction[];
                var variable = instruction.Operand as VariableDefinition;
                var parameter = instruction.Operand as ParameterDefinition;
                map[instruction].Operand = jump != null ? (object)map[jump]
                    : jumps != null ? jumps.Select(j => map[j]).ToArray()
                    : variable != null ? copy.Body.Variables[variable.Index]
                    : parameter != null ? copy.Parameters[parameter.Index]
                    : ImportOperand(game, instruction.Operand);
            }
            foreach (var block in original.Body.ExceptionHandlers)
            {
                copy.Body.ExceptionHandlers.Add(new ExceptionHandler(block.HandlerType)
                {
                    TryStart = map[block.TryStart],
                    TryEnd = block.TryEnd == null ? null : map[block.TryEnd],
                    HandlerStart = map[block.HandlerStart],
                    HandlerEnd = block.HandlerEnd == null ? null : map[block.HandlerEnd],
                    FilterStart = block.FilterStart == null ? null : map[block.FilterStart],
                    CatchType = block.CatchType == null ? null : ImportType(game, block.CatchType)
                });
            }
        }
    }

    private static IEnumerable<TypeDefinition> Nested(TypeDefinition type)
    {
        yield return type;
        foreach (var inner in type.NestedTypes)
            foreach (var descendant in Nested(inner)) yield return descendant;
    }

    private static bool IsGameSetupOrPreview(MethodDefinition method)
    {
        string type = method.DeclaringType.FullName;
        return method.IsConstructor || IsHelper(type) || type == "Support" || type == "IntArray" ||
            type == "SaveLoadManager" || type == "PrologueController" || type == "GameSelectController" ||
            type == "ThisParty" || method.Name.IndexOf("Preview", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static bool IsTransfer(MethodDefinition method, int offset)
    {
        // Exact instruction offsets in the checked 1.3.7 input. These writes
        // move value between ledgers and must not create a second payment.
        string name = method.DeclaringType.FullName + "." + method.Name;
        switch (name)
        {
            case "PartyController.ButtonFamilyChanges": return offset == 174;
            case "PartyController.ButtonChanges": return offset == 17464 || offset == 17643;
            case "GameUtils.MinisterAIMoneyRechange": return true;
            case "GameUtils.MinisterAIChanges": return offset == 2194 || offset == 2223;
            case "MinistryController.ButtonThis": return offset == 666 || offset == 1723 || offset == 1751;
            case "EventKosycinScript.GetEventText":
                return offset == 10807 || offset == 11179 || offset == 20224 || offset == 21089;
            case "EventsScript.GetEventText":
                return offset == 124706 || offset == 125453 || offset == 126327 || offset == 127031;
            case "EventsScript.GetEventResultAndProcessIt2":
                return offset == 178899 || offset == 179218 || offset == 179537 || offset == 179856;
            default: return false;
        }
    }

    private static bool IsRelative(Instruction instruction, Func<Instruction, bool> readsPrevious)
    {
        if (instruction.Previous == null ||
            (instruction.Previous.OpCode != OpCodes.Add && instruction.Previous.OpCode != OpCodes.Sub)) return false;
        var prior = instruction.Previous.Previous;
        for (int i = 0; prior != null && i < 40; i++, prior = prior.Previous)
        {
            if (readsPrevious(prior)) return true;
            if (prior.OpCode.FlowControl == FlowControl.Branch ||
                prior.OpCode.FlowControl == FlowControl.Return || prior.OpCode == OpCodes.Throw) return false;
        }
        return false;
    }

    private static bool Getter(Instruction instruction, string type, string name)
    {
        var call = instruction.Operand as MethodReference;
        return call != null && call.Name == name && call.DeclaringType.FullName == type;
    }

    private static bool IsMembershipDues(MethodDefinition method, Instruction instruction, FieldReference field)
    {
        return method.DeclaringType.FullName == "GameUtils" && method.Name == "PartyAIChanges" &&
            instruction.Offset == 0x4d7 && field.Name == "money" && instruction.Previous.OpCode == OpCodes.Add;
    }

    private static MethodDefinition FindReplacement(Instruction instruction, MethodDefinition method, TypeDefinition helper)
    {
        if (instruction.OpCode == OpCodes.Stfld)
        {
            var field = (FieldReference)instruction.Operand;
            if (field.DeclaringType.FullName == "ThisParty" && (field.Name == "money" || field.Name == "admin") &&
                !IsTransfer(method, instruction.Offset) && (IsMembershipDues(method, instruction, field) ||
                    IsRelative(instruction, op => op.OpCode == OpCodes.Ldfld &&
                        ((FieldReference)op.Operand).FullName == field.FullName)))
            {
                string verb = instruction.Previous.OpCode == OpCodes.Add ? "Add" : "Subtract";
                string metric = field.Name == "money" ? "Money" : "Admin";
                return helper.Methods.Single(m => m.Name == verb + metric);
            }
        }
        if (instruction.OpCode != OpCodes.Call && instruction.OpCode != OpCodes.Callvirt) return null;
        var target = (MethodReference)instruction.Operand;
        if (target.DeclaringType.FullName == "IntArray" && target.Name == "set_Item" &&
            IsRelative(instruction, op => Getter(op, "IntArray", "get_Item")))
            return helper.Methods.Single(m => m.Name == "StoreMetric");
        return null;
    }

    private static void WidenShortBranches(MethodDefinition method)
    {
        var wideBranches = new Dictionary<Code, OpCode>
        {
            { Code.Br_S, OpCodes.Br }, { Code.Brfalse_S, OpCodes.Brfalse }, { Code.Brtrue_S, OpCodes.Brtrue },
            { Code.Beq_S, OpCodes.Beq }, { Code.Bne_Un_S, OpCodes.Bne_Un },
            { Code.Bge_S, OpCodes.Bge }, { Code.Bge_Un_S, OpCodes.Bge_Un },
            { Code.Bgt_S, OpCodes.Bgt }, { Code.Bgt_Un_S, OpCodes.Bgt_Un },
            { Code.Ble_S, OpCodes.Ble }, { Code.Ble_Un_S, OpCodes.Ble_Un },
            { Code.Blt_S, OpCodes.Blt }, { Code.Blt_Un_S, OpCodes.Blt_Un }, { Code.Leave_S, OpCodes.Leave }
        };
        foreach (var instruction in method.Body.Instructions)
            if (instruction.OpCode.OperandType == OperandType.ShortInlineBrTarget)
                instruction.OpCode = wideBranches[instruction.OpCode.Code];
    }

    private static void PatchBalancePercentages(ModuleDefinition game, TypeDefinition helper, StreamWriter audit)
    {
        var calculate = helper.Methods.Single(m => m.Name == "PercentOfBalance");
        int count = 0;
        foreach (var method in game.Types.SelectMany(Nested).SelectMany(t => t.Methods))
        {
            if (!method.HasBody || IsHelper(method.DeclaringType.FullName)) continue;
            var code = method.Body.Instructions;
            var percentages = new List<Instruction>();
            for (int index = 0; index + 4 < code.Count; index++)
            {
                var load = code[index];
                var field = load.Operand as FieldReference;
                if (load.OpCode != OpCodes.Ldfld || field.DeclaringType.FullName != "ThisParty" ||
                    (field.Name != "money" && field.Name != "admin")) continue;
                var rate = code[index + 1];
                var denominator = code[index + 3];
                if (rate.OpCode == OpCodes.Ldc_I4_S && ((sbyte)rate.Operand == 10 || (sbyte)rate.Operand == 20) &&
                    code[index + 2].OpCode == OpCodes.Mul && denominator.OpCode == OpCodes.Ldc_I4_S &&
                    (sbyte)denominator.Operand == 100 && code[index + 4].OpCode == OpCodes.Div)
                    percentages.Add(code[index + 4]);
            }

            if (percentages.Count == 0) continue;
            WidenShortBranches(method);
            foreach (var divide in percentages)
            {
                var multiply = divide.Previous.Previous;
                multiply.OpCode = OpCodes.Nop;
                divide.Previous.OpCode = OpCodes.Nop;
                divide.Previous.Operand = null;
                divide.OpCode = OpCodes.Call;
                divide.Operand = calculate;
                audit.WriteLine("{0}\t0x{1:X}\tPercentOfBalance", method.FullName, divide.Offset);
                count++;
            }
        }
        if (count != 44) throw new InvalidDataException("Unexpected number of party balance percentage sites: " + count);
    }

    private static void ProtectStartingBudget(ModuleDefinition game, TypeDefinition helper, StreamWriter audit)
    {
        var start = game.GetType("PrologueController").Methods.Single(m => m.Name == "StartChanges");
        var call = start.Body.Instructions.Single(i => i.OpCode == OpCodes.Call && Getter(i, "GameUtils", "FormBudget"));
        if (call.Previous.OpCode != OpCodes.Ldc_I4_0) throw new InvalidDataException("Unexpected starting calculation");
        call.Operand = helper.Methods.Single(m => m.Name == "InitializeBudget");
        audit.WriteLine("{0}\t0x{1:X}\tInitializeBudget", start.FullName, call.Offset);
    }

    private static void PatchMinistryFunding(ModuleDefinition game, StreamWriter audit)
    {
        var funding = game.GetType(FundingType);
        var settlement = game.GetType("GameUtils").Methods.Single(m => m.Name == "MinisterMoneyChanges");
        var code = settlement.Body.Instructions;
        var il = settlement.Body.GetILProcessor();
        var subtractCost = code.Single(i => i.Offset == 0x140);
        var subtractCharge = code.Single(i => i.Offset == 0x1ce);
        var first = code.Single(i => i.Offset == 0x234);
        var next = code.Single(i => i.Offset == 0x30a);
        var replaced = new HashSet<Instruction>(code.SkipWhile(i => i != first).TakeWhile(i => i != next));
        if (first.OpCode != OpCodes.Ldarg_0 ||
            ((FieldReference)first.Next.Operand).FullName != "ThisParty[] GameState::parties" ||
            first.Previous.OpCode != OpCodes.Bge || first.Previous.Operand != next ||
            subtractCost.OpCode != OpCodes.Ldarg_0 || code.Single(i => i.Offset == 0x15c).OpCode != OpCodes.Stfld ||
            subtractCharge.OpCode != OpCodes.Ldarg_0 || subtractCharge.Previous.OpCode != OpCodes.Stloc_0 ||
            code.Single(i => i.Offset == 0x1df).OpCode != OpCodes.Stfld ||
            code.Where(i => !replaced.Contains(i)).Any(i =>
                (i.Operand is Instruction && replaced.Contains((Instruction)i.Operand)) ||
                (i.Operand is Instruction[] && ((Instruction[])i.Operand).Any(replaced.Contains))) ||
            settlement.Body.HasExceptionHandlers)
            throw new InvalidDataException("Unexpected ministry funding settlement");

        WidenShortBranches(settlement);
        foreach (var instruction in code.Where(replaced.Contains).Skip(1).ToArray()) il.Remove(instruction);
        var index = Instruction.Create(OpCodes.Ldloc_1);
        il.InsertAfter(first, index);
        il.InsertAfter(index, Instruction.Create(OpCodes.Call,
            funding.Methods.Single(m => m.Name == "TopUpFromParty")));

        // Allocation is in local 0. Both native grant branches enter this
        // instruction, so preserve it as the start of the receipt hook.
        var grantIndex = Instruction.Create(OpCodes.Ldloc_1);
        var grant = Instruction.Create(OpCodes.Ldloc_0);
        var record = Instruction.Create(OpCodes.Call,
            funding.Methods.Single(m => m.Name == "RecordOperatingBudget"));
        il.InsertAfter(subtractCost, grantIndex);
        il.InsertAfter(grantIndex, grant);
        il.InsertAfter(grant, record);
        il.InsertAfter(record, Instruction.Create(OpCodes.Ldarg_0));

        il.InsertBefore(subtractCharge, Instruction.Create(OpCodes.Ldloc_1));
        il.InsertBefore(subtractCharge, Instruction.Create(OpCodes.Ldloc_0));
        il.InsertBefore(subtractCharge, Instruction.Create(OpCodes.Call,
            funding.Methods.Single(m => m.Name == "RecordOperatingCharge")));

        var entry = code[0];
        il.InsertBefore(entry, Instruction.Create(OpCodes.Ldarg_0));
        il.InsertBefore(entry, Instruction.Create(OpCodes.Call,
            funding.Methods.Single(m => m.Name == "BeginSettlement")));
        audit.WriteLine("{0}\t0x{1:X}\tTopUpFromParty", settlement.FullName, first.Offset);

        var status = game.GetType("SaveNameLayout").Methods.Single(m => m.Name == "MinistryBudgetStatus");
        var returns = status.Body.Instructions.Where(i => i.OpCode == OpCodes.Ret).ToArray();
        var title = status.Body.Instructions.Single(i => i.OpCode == OpCodes.Ldstr &&
            (string)i.Operand == "用党费自动补足部门预算\n当前");
        if (returns.Length != 2) throw new InvalidDataException("Unexpected ministry funding tooltip");
        title.Operand = "用党库自动补足部门预算\n当前";
        il = status.Body.GetILProcessor();
        var details = funding.Methods.Single(m => m.Name == "BudgetDetails");
        foreach (var exit in returns)
        {
            exit.OpCode = OpCodes.Ldarg_0;
            var loadIndex = Instruction.Create(OpCodes.Ldarg_1);
            var loadButton = Instruction.Create(OpCodes.Ldarg_2);
            var call = Instruction.Create(OpCodes.Call, details);
            il.InsertAfter(exit, loadIndex);
            il.InsertAfter(loadIndex, loadButton);
            il.InsertAfter(loadButton, call);
            il.InsertAfter(call, Instruction.Create(OpCodes.Ret));
        }
    }

    private static void AddDifficultyMenu(ModuleDefinition game)
    {
        var controller = game.GetType("GameSelectController");
        var menu = game.GetType(MenuType);
        var awake = controller.Methods.Single(m => m.Name == "Awake");
        var attach = menu.Methods.Single(m => m.Name == "Attach");
        var exits = awake.Body.Instructions.Where(i => i.OpCode == OpCodes.Ret).ToArray();
        var il = awake.Body.GetILProcessor();
        foreach (var exit in exits)
        {
            exit.OpCode = OpCodes.Ldarg_0;
            var call = Instruction.Create(OpCodes.Call, attach);
            il.InsertAfter(exit, call);
            il.InsertAfter(call, Instruction.Create(OpCodes.Ret));
        }

        var button = controller.Methods.Single(m => m.Name == "ButtonPress" && m.Parameters.Count == 1);
        var buttonIl = button.Body.GetILProcessor();
        var first = button.Body.Instructions[0];
        var commit = menu.Methods.Single(m => m.Name == "CommitBeforeStart");
        buttonIl.InsertBefore(first, Instruction.Create(OpCodes.Ldarg_1));
        buttonIl.InsertBefore(first, Instruction.Create(OpCodes.Call, commit));

        var scale = game.GetType("SizeScript").Methods.Single(m => m.Name == "Awake");
        var scaleIl = scale.Body.GetILProcessor();
        var firstScale = scale.Body.Instructions[0];
        scaleIl.InsertBefore(firstScale, Instruction.Create(OpCodes.Ldarg_0));
        scaleIl.InsertBefore(firstScale, Instruction.Create(OpCodes.Call,
            menu.Methods.Single(m => m.Name == "TrackDifficultyRoot")));

        if (controller.Methods.Any(m => m.Name == "LateUpdate"))
            throw new InvalidDataException("Difficulty controller already has a LateUpdate method");
        var resize = new MethodDefinition("LateUpdate", MethodAttributes.Private | MethodAttributes.HideBySig,
            game.TypeSystem.Void);
        controller.Methods.Add(resize);
        var resizeIl = resize.Body.GetILProcessor();
        resizeIl.Emit(OpCodes.Ldarg_0);
        resizeIl.Emit(OpCodes.Call, menu.Methods.Single(m => m.Name == "RefreshDifficultyLayout"));
        resizeIl.Emit(OpCodes.Ret);

        PatchSceneReturn(game, "SimpleSceneScwitch", "OnMouseDown", "LoadSceneAsync");
        PatchSceneReturn(game, "SceneSwitch", "Update", "LoadScene");
    }

    private static void PatchSceneReturn(ModuleDefinition game, string type, string method, string loader)
    {
        var switcher = game.GetType(type).Methods.Single(m => m.Name == method);
        var nativeCall = switcher.Body.Instructions.Single(i => i.OpCode == OpCodes.Call &&
            Getter(i, "UnityEngine.SceneManagement.SceneManager", loader));
        nativeCall.Operand = game.GetType(MenuType).Methods.Single(m => m.Name == loader);
    }

    private static int Main(string[] args)
    {
        if (args.Length != 4 && args.Length != 5) return 2;
        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(args[0])));
        if (args.Length == 5) resolver.AddSearchDirectory(Path.GetFullPath(args[4]));
        using (var game = ModuleDefinition.ReadModule(args[0], new ReaderParameters
        {
            InMemory = true,
            AssemblyResolver = resolver
        }))
        using (var template = ModuleDefinition.ReadModule(args[1]))
        using (var audit = new StreamWriter(args[3]))
        {
            if (game.GetType(SettlementType) != null) throw new InvalidDataException("Patch already present");
            ImportHelpers(game, new[] { SettlementType, SettingsType, MenuType, FundingType, BriberyType, BribeMenuType,
                CabinetBriberyType, OppositionBriberyType, LegislationSettingsType, CabinetPortfolioType, CabinetPortfolioMenuType, MediaBanType }
                .Select(template.GetType).ToArray());
            var helper = game.GetType(SettlementType);
            var regionMultiplier = game.GetType("SaveNameLayout").Methods.Single(m => m.Name == "RegionGainHundredths");
            regionMultiplier.Body = new MethodBody(regionMultiplier);
            var regionIl = regionMultiplier.Body.GetILProcessor();
            regionIl.Emit(OpCodes.Call, game.GetType(SettingsType).Methods.Single(m => m.Name == "get_EffectiveMultiplier"));
            regionIl.Emit(OpCodes.Ret);
            PatchMinistryFunding(game, audit);
            BuildMinistryFunding.CorrectAutoFundingIcon(game, audit);
            BuildMinistryFunding.LabelBudgetProjection(game, audit);
            var counts = new Dictionary<string, int>();
            foreach (var method in game.Types.SelectMany(Nested).SelectMany(t => t.Methods))
            {
                if (!method.HasBody || IsGameSetupOrPreview(method) ||
                    (method.DeclaringType.FullName == "GameUtils" && method.Name == "HandleReform")) continue;
                foreach (var instruction in method.Body.Instructions)
                {
                    var replacement = FindReplacement(instruction, method, helper);
                    if (replacement == null) continue;
                    audit.WriteLine("{0}\t0x{1:X}\t{2}", method.FullName, instruction.Offset, replacement.Name);
                    // The adjacent add/sub normally consumes two Int32 values.
                    // Pass both straight to the replacement to avoid wrapping before settlement.
                    if (instruction.OpCode == OpCodes.Stfld) instruction.Previous.OpCode = OpCodes.Nop;
                    instruction.OpCode = OpCodes.Call;
                    instruction.Operand = replacement;
                    counts[replacement.Name] = counts.ContainsKey(replacement.Name) ? counts[replacement.Name] + 1 : 1;
                }
            }
            foreach (string name in new[] { "AddMoney", "SubtractMoney", "AddAdmin", "SubtractAdmin", "StoreMetric" })
                if (!counts.ContainsKey(name)) throw new InvalidDataException("No matching gameplay sites: " + name);
            ProtectStartingBudget(game, helper, audit);
            AddDifficultyMenu(game);
            PatchBalancePercentages(game, helper, audit);
            BuildLegislativeBribery.Apply(game, WidenShortBranches, audit);
            BuildCabinetBribery.Apply(game, WidenShortBranches);
            BuildMediaBan.Apply(game, WidenShortBranches);
            foreach (var count in counts.OrderBy(c => c.Key)) Console.WriteLine("{0} {1}", count.Key, count.Value);
            game.Write(args[2], new WriterParameters { Timestamp = 0 });
        }
        return 0;
    }
}
