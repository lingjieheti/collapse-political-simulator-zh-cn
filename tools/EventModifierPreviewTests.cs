using System;
using System.Linq;

class GameState { public int[] modifies = new int[225]; }
class LanguageManager
{
    public static LanguageManager inst = new LanguageManager();
    public string[] gui_text = new string[1700], system_text = new string[1700];
    public string GetModificatorName(int id) { return "当前修正"; }
    public string GetModificatorDesc(int id) { return "状态详情|每月支出100"; }
}

// The game's language detection and numeric lookup are separate from its UI.
internal static partial class SaveNameLayout
{
    static bool chinese;
    public static bool ChineseHud() { return chinese; }
    static void Check(bool ok, string label) { if (!ok) throw new Exception(label); }
    static string TestEcology(string template, object[] native, int level, int other)
    {
        int[] values = new int[120];
        for (int i = 115; i < 120; i++) values[i] = other;
        values[115] = level;
        return EcologyDescription(template, native, values, 115);
    }

    public static int Main()
    {
        var state = new GameState();
        state.modifies[108] = 1;
        var language = LanguageManager.inst;
        language.gui_text[1477] = "教育：苏式学制|原制度";
        language.gui_text[1478] = "欧洲学制|预算 −70";
        language.gui_text[1479] = "提前分科|预算 −100";
        language.gui_text[1480] = "苏式延长学制|预算 −100";
        var answers = new[] { -2818, -2818, -2818, 4367 };
        var costs = new[] { "教育部预算: -300", "教育部预算: -400", "教育部预算: -200", null };
        var tips = (string[])costs.Clone();
        var entries = new string[5000];
        entries[2818] = "预算不足";
        entries[4364] = "采用欧洲学制";
        entries[4365] = "采用欧洲学制（提前分科）";
        entries[4366] = "延长苏式义务教育";
        FillEventModifierHints(state, 487, answers, tips);
        Check(tips.SequenceEqual(costs), "non-Chinese must retain stock hints");
        Check(LockedReformCaption(entries, 2818, 487, 0, tips) == entries[2818], "non-Chinese disabled label");
        chinese = true;
        const string ecology = "{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}";
        var field = new object[] { 0, "西部", 0, 0, 0, 0, 0, 0 };
        Check(TestEcology(ecology, field, 650, 650) == "65|西部|+2.25|+1.5|+0.1|+0.1|+0.15|+1.5|+1", "high ecology");
        Check(TestEcology(ecology, field, 350, 350) == "35|西部|−2.25|−1.5|−0.1|−0.1|−0.15|−1.5|−1", "low ecology");
        Check(TestEcology(ecology, field, 500, 500) == "50|西部|0|0|0|0|0|0|0", "neutral ecology");
        Check(TestEcology(ecology, field, 501, 500) == "50.1|西部|+0.015|+0.01|0|0|0|+0.01|0", "ecology precision");
        Check(TestEcology(ecology, field, 100, 900).EndsWith("|+1"), "power uses all five regions");
        Check(IndustryDisplayTier(-3) == 0 && IndustryDisplayTier(4) == 4, "industry tier floor");
        Check(ShowRegionalEcology(false, 115, 8) && !ShowRegionalEcology(false, 114, 8) &&
            !ShowRegionalEcology(false, 119, 9) && ShowRegionalEcology(true, 114, 8), "regional ecology filter");
        FillEventModifierHints(state, 487, answers, tips);
        for (int i = 0; i < 3; i++) {
            Check(tips[i].StartsWith("教育部一次支出") && tips[i].Contains("月初基础效果"), "cost and effect");
            Check(answers[i] == -2818 && LockedReformCaption(entries, 2818, 487, i, tips) == entries[4364 + i],
                  "original negative input with distinct disabled captions");
        }
        Check(tips[3].Contains("沿用苏式学制") && tips[3].Contains("再次提出"), "postponement");
        Check(state.modifies[108] == 1, "preview changed active education policy");
        Check(LockedReformCaption(entries, 2818, 487, 0, costs) == entries[2818], "Lua caption must pass through");
        Check(LockedReformCaption(new string[5000], 2818, 487, 0, tips) == "当前无法选择此项。" &&
              LockedReformCaption(null, 2818, 487, 0, tips) == "当前无法选择此项。" &&
              LockedReformCaption(new string[3], 2818, 487, 0, tips) == "当前无法选择此项。",
              "missing reason and option must remain printable by the stock renderer");
        language.gui_text = null;
        tips = (string[])costs.Clone();
        FillEventModifierHints(state, 487, answers, tips);
        Check(tips[3].Contains("沿用现行学制") && tips[0].Contains("支出300"), "missing table fallback");
        language.gui_text = new string[1700];
        language.gui_text[1002] = "甲总统|效果甲";
        language.gui_text[1003] = "乙总统|效果乙";
        tips = new string[2];
        FillEventModifierHints(state, 816, new[] { 1, 2 }, tips);
        Check(tips[0].Contains("甲总统或乙总统") && tips[1].Contains("乙总统"), "conditional and certain options");
        language.system_text[25 + 338] = "降低犯罪率|原承诺";
        language.system_text[27 + 338] = "改善养老金|新承诺";
        state.modifies[25] = 100;
        tips = new string[16];
        FillEventModifierHints(state, 670, new int[16], tips);
        Check(tips[6].Contains("移除修正：降低犯罪率") && tips[6].Contains("启用修正：改善养老金"),
              "page two must distinguish old and proposed promises");
        Check(state.modifies[25] == 100 && state.modifies[27] == 0, "hover changed pledges");
        int[] events = { 478, 479, 482, 485, 487, 488, 490 };
        int[] reasons = { 2812, 2818, 4339, 2818, 2818, 2815, 2814 };
        int[] titles = { 4304, 4314, 4335, 4352, 4364, 4374, 4386 };
        foreach (int e in events) {
            int j = Array.IndexOf(events, e);
            int count = e == 490 ? 2 : 3;
            answers = Enumerable.Repeat(-reasons[j], count).Concat(new[] { 123 }).ToArray();
            tips = Enumerable.Repeat("预算: -100", count).Concat(new string[] { null }).ToArray();
            for (int i = 0; i < count; i++) entries[titles[j] + i] = "方案" + i;
            FillEventModifierHints(state, e, answers, tips);
            for (int i = 0; i < count; i++) {
                Check(answers[i] == (e == 485 ? -2815 : -reasons[j]), "original gate or corrected defence reason");
                Check(LockedReformCaption(entries, -answers[i], e, i, tips) == "方案" + i, "unique locked reform labels");
            }
            Check(!String.IsNullOrEmpty(tips[count]), "all reform opt-outs must explain their outcome");
        }
        return 0;
    }
}
