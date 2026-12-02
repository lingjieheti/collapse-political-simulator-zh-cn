using System;
using System.Globalization;

internal static partial class SaveNameLayout
{
    // The second build stage binds this getter to the same live setting used
    // by PlayerGainSettlement, after that type has been added to the game.
    static int RegionGainHundredths() { return 100; }

    static int RegionGain(int increase)
    {
        return increase <= 0 ? increase : (int)Math.Min(int.MaxValue, ((long)increase * RegionGainHundredths() + 50) / 100);
    }

    static string RegionNumber(int value, bool tenths)
    {
        return tenths ? (value / 10m).ToString("0.0", CultureInfo.InvariantCulture) : value.ToString(CultureInfo.InvariantCulture);
    }

    static string RegionSigned(int value, bool tenths)
    {
        return (value > 0 ? "+" : "") + RegionNumber(value, tenths);
    }

    static int RegionBoundedChange(IntArray data, int index, int change)
    {
        int before = data[index];
        return (int)Math.Max(data.min, Math.Min((long)data.max, (long)before + change)) - before;
    }

    static string RegionCoalitionPreview(GameState s)
    {
        if (!GameUtils.IsViaCoalitionPortfolio(s, 1) && !GameUtils.IsViaCoalitionPortfolio(s, 3)) return "";
        return "\n与执政联盟伙伴的关系 " + RegionSigned(-Math.Min(250, s.ourcoalition.data[0]), true) + "。";
    }

    static string RegionLocalAction(GameState s, Region district, int code)
    {
        int party = (int)s.party;
        var player = s.parties[party];
        if (code == 9) {
            return "本届选举进入舞弊状态。当地贫困、中间、精英阶层对本党的支持率依次变动 " +
                RegionSigned(-Math.Min(30, district.class_support[0][party]), true) + "、" +
                RegionSigned(-Math.Min(30, district.class_support[1][party]), true) + "、" +
                RegionSigned(-Math.Min(30, district.class_support[2][party]), true) + " 个百分点。" + RegionCoalitionPreview(s);
        }
        int money = code == 16 ? RegionGain(30) : (code == 17 ? -100 : RegionGain(10));
        money = (int)(Math.Min(int.MaxValue, (long)player.money + money) - player.money);
        string impact = "本党资金 " + RegionSigned(money, true) + "，行政资源 −1.0。";
        if (code == 16)
            return impact + "\n小企业营商环境 " + RegionSigned(RegionBoundedChange(district.data, 3, -5), true) +
                "，地区腐败 " + RegionSigned(RegionBoundedChange(district.data, 6, 1), true) +
                "。\n中间阶层激进度 " + RegionSigned(RegionBoundedChange(district.class_data, 4, 25), true) +
                "，精英阶层激进度 " + RegionSigned(RegionBoundedChange(district.class_data, 5, 25), true) +
                "，精英阶层对本党支持率 " + RegionSigned(Math.Min(2, 1000 - district.class_support[2][party]), true) + " 个百分点。";
        if (code == 17)
            return impact + "\n地区腐败 " + RegionSigned(RegionBoundedChange(district.data, 6, 5), true) +
                "，贫困阶层激进度 " + RegionSigned(RegionBoundedChange(district.class_data, 3, -10), true) +
                "，精英阶层激进度 " + RegionSigned(RegionBoundedChange(district.class_data, 5, 10), true) +
                "。\n贫困阶层需求满足度 " + RegionSigned(RegionBoundedChange(district.class_data, 6, 10), true) +
                "，对本党支持率 " + RegionSigned(Math.Min(3, 1000 - district.class_support[0][party]), true) + " 个百分点。";
        return impact + "\n地区犯罪 " + RegionSigned(RegionBoundedChange(district.data, 1, 5), true) +
            "，贫困阶层激进度 " + RegionSigned(RegionBoundedChange(district.class_data, 3, 25), true) +
            "，中间阶层激进度 " + RegionSigned(RegionBoundedChange(district.class_data, 4, 25), true) +
            "，中间阶层对本党支持率 " + RegionSigned(Math.Min(2, 1000 - district.class_support[1][party]), true) + " 个百分点。";
    }

    static string RegionFactionSettlement(GameState state, int project, bool build)
    {
        int faction;
        switch (project) {
        case 0: faction = 0; break;
        case 1: faction = 4; break;
        case 3: faction = 5; break;
        case 4: faction = 2; break;
        case 6: faction = 1; break;
        default: return "";
        }
        var group = state.factions[faction];
        int player = (int)state.party;
        int relation = RegionBoundedChange(group.rel, player, build ? RegionGain(100) : -100);
        int influence = RegionBoundedChange(group.data, 1, build ? 50 : -50);
        // The game bases every group's new national influence on faction 0,
        // even when the affected group has a different current value.
        int prior = group.data[4];
        int projected = build ? (int)((float)state.factions[0].data[4] * 1.1f) :
                                (int)((float)state.factions[0].data[4] * 0.9f);
        int next = Math.Max(group.data.min, Math.Min(group.data.max, projected));
        string name = LanguageManager.inst.GetFactionName(faction).Replace(" ", "").Replace("\n", "").Trim();
        return "\n" + name + "：与本党关系 " + RegionSigned(relation, true) +
            "，本党对其影响力 " + RegionSigned(influence, true) + "。\n该组织的国内影响力 " +
            RegionNumber(prior, true) + " → " + RegionNumber(next, true) + "（" + RegionSigned(next - prior, true) + "）。";
    }

    static string RegionProjectMonth(GameState s, int project, int governor)
    {
        // Support[] uses thousandths, party relations and local metrics use
        // tenths. The treasury is displayed in whole units. These are one
        // project's contributions, before other projects and monthly changes.
        int relationshipGain = governor == (int)s.party ? RegionGain(50) : 50;
        switch (project) {
        case 0:
            return "当地投资吸引力 +1.2，精英阶层需求满足度 +0.5。\n国库按当时余额的1%结算，向零取整；按当前余额 " +
                RegionNumber(s.budget, false) + "，变动 " + RegionSigned(s.budget / 100, false) +
                "。\n卡特尔国内影响力 +0.5，对美关系 +0.5；工会与地区执政党的关系 −0.5。";
        case 1:
            return "贫困、中间、精英阶层对地区执政党的支持率分别 +0.3、+0.2、+0.1 个百分点，激进度分别 −1.0、−0.6、−0.2。\n教会与地区执政党的关系 " +
                RegionSigned(governor == (int)s.party ? RegionGain(25) : 25, true) + "，教会国内影响力 +0.5。";
        case 2:
            return "贫困、中间阶层对地区执政党的支持率分别 +0.3、+0.2 个百分点，激进度分别 −1.5、−1.0，需求满足度分别 +0.8、+0.4。\n贫困阶层的人口增长系数 +5，实际人数还受寿命和人口流动影响。";
        case 3:
            return "中间阶层对地区执政党的支持率 +0.5 个百分点；贫困、中间、精英阶层的激进度分别 −0.5、−1.5、−0.5。\n贫困、中间阶层需求满足度分别 +0.8、+0.4。";
        case 4:
            return "贫困、中间阶层对地区执政党的支持率各 +0.3 个百分点，需求满足度各 +1.2。\n两者的人口增长系数分别 +5、+2，实际人数还受寿命和人口流动影响。";
        case 5:
            return "国家预算 +150，卡特尔与地区执政党的关系 " + RegionSigned(relationshipGain, true) + "。";
        default:
            return "地区犯罪率、腐败程度各 −1.0，内务部和国防部工作效率各 +0.8。\n军官俱乐部与地区执政党的关系 " +
                RegionSigned(governor == (int)s.party ? RegionGain(25) : 25, true) + "，军官俱乐部国内影响力 +0.5。";
        }
    }

    public static string RegionSettlementPreview(RegionWindowController panel, int code, int slot)
    {
        if (!ChineseHud() || panel.neighbor || panel.region < 0 || panel.region > 5 || !GlobalScript.inst) return null;
        var state = GlobalScript.inst.gameState;
        if (state == null) return null;
        const string now = "\n\n<color=#703746>立即生效</color>\n";
        const string monthly = "\n<color=#703746>每月基础变化</color>\n";
        if (panel.region == 5) {
            if (code < 39 || code > 41) return null;
            string cost = code == 40 ? "本党资金 −10.0。\n" : "";
            return now + cost + "当地对我国的依赖度 " +
                RegionSigned(RegionBoundedChange(state.dmz, 5, code == 39 ? -10 : 1), false) + "，当地忠诚度 " +
                RegionSigned(RegionBoundedChange(state.dmz, 1, code == 41 ? -10 : 1), false) + " 个百分点。" +
                (code == 41 ? RegionCoalitionPreview(state) : "");
        }
        if (state.regions == null || panel.region >= state.regions.Length) return null;
        var region = state.regions[panel.region];
        if (code == 9 || (code >= 16 && code <= 18)) return now + RegionLocalAction(state, region, code);
        if (code == 11) {
            int revenue = GameUtils.RegionBudgetContribution(region, state);
            int governor = region.data[0];
            int gain = governor == (int)state.party ? RegionGain(revenue) : revenue;
            return now + "本党行政资源 −1.0，采用地区发展方针 2。" + monthly +
                "这笔地区税款改入地区执政党的账户，国库不再收到它。按当前地区数据，国库原应计入 " +
                RegionSigned(revenue, false) + "，改由地区执政党资金 " + RegionSigned(gain, true) + "。地区腐败程度 +0.5。";
        }
        if (code < 101 || code > 108) return null;
        bool build = code != 108;
        int project = build ? code - 101 :
            (slot >= 0 && slot < region.buildings.Length ? region.buildings[slot] : -1);
        if (project < 0 || project > 6) return now + "请先选择一个已实施的项目。";
        string result = now + (build ? "部门预算 -500，实施该项目。" : "本党行政资源 −5.0，停止该项目的后续效果。");
        result += RegionFactionSettlement(state, project, build);
        return build ? result + monthly + RegionProjectMonth(state, project, region.data[0]) : result;
    }
}
