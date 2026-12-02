using System.Text;
using UnityEngine;

internal static partial class SaveNameLayout
{
    static bool RegionRequirement(StringBuilder tip, string caption, bool met)
    {
        if (tip != null) {
            if (tip.Length > 0) tip.Append('\n');
            tip.Append(caption).Append(met ? " <color=green>☑</color>" : " <color=red>☐</color>");
        }
        return met;
    }

    // Match the stock click handlers. Resource balances are stored in tenths.
    static bool RegionActionAvailable(RegionWindowController panel, int code, StringBuilder tip)
    {
        var state = GlobalScript.inst.gameState;
        var rows = LanguageManager.inst.gui_text;
        int party = (int)state.party;
        var player = state.parties[party];
        bool available = true;
        if (code <= 18) {
            var district = state.regions[panel.region];
            if (tip != null && code >= 10) tip.Append(rows[610 + code]);
            available &= RegionRequirement(tip, rows[214], district.data[0] == party);
            if (code <= 9) {
                available &= RegionRequirement(tip, rows[216], !district.frauds);
                if (code == 7) available &= RegionRequirement(tip, rows[215], player.admin >= 100);
                if (code == 8) available &= RegionRequirement(tip, rows[217], player.money >= 100);
                if (code == 9) available &= RegionRequirement(tip, rows[218],
                    GameUtils.HasPortfolioAccess(state, 1) || GameUtils.HasPortfolioAccess(state, 3));
                if (tip != null) tip.Append("\n下次选举：").Append(state.next_elections.ToString("yyyy-MM-dd",
                    System.Globalization.CultureInfo.InvariantCulture));
            } else {
                available &= RegionRequirement(tip, rows[219], player.admin >= 10);
                if (code <= 15) available &= RegionRequirement(tip, "尚未采用这项发展方针", district.data[7] != code - 10);
                else if (code == 17) available &= RegionRequirement(tip, rows[217], player.money >= 100);
                else available &= RegionRequirement(tip, rows[220], player.money >= 10);
            }
            return available;
        }
        if (tip != null && code <= 35) tip.Append(rows[599 + code]);
        if (!state.events_done[80]) {
            string condition = tip == null ? null : rows[1148] + "（" + state.somethings[8] + "）";
            available &= RegionRequirement(tip, condition, false);
        }
        if (code != 40 && code != 41) {
            bool authority = (state.laws[19] <= 3 && state.prez_num == party) ||
                             (state.laws[19] >= 3 && state.ministers[0].owner == party);
            available &= RegionRequirement(tip, rows[222], authority);
        }
        if (code == 33 || code == 38 || code == 41)
            available &= RegionRequirement(tip, "本党不是社会党", state.party != Party.socialist);
        if (code <= 35) available &= RegionRequirement(tip, rows[223], state.dmz[3] != code - 30);
        else if (code <= 38) available &= RegionRequirement(tip, rows[224], state.somethings[7] <= 0);
        else if (code == 39) available &= RegionRequirement(tip, rows[221], state.dmz[5] >= 10);
        else if (code == 40) available &= RegionRequirement(tip, rows[217], player.money >= 100);
        else available &= RegionRequirement(tip, rows[218],
            GameUtils.HasPortfolioAccess(state, 1) || GameUtils.HasPortfolioAccess(state, 3));
        return available;
    }

    public static string RegionActionConditions(string native, RegionWindowController panel, int code)
    {
        if (!ChineseHud() || panel.neighbor || panel.region < 0 || panel.region > 5 ||
            !(panel.region == 5 ? code >= 30 && code <= 41 : code >= 7 && code <= 18)) return native;
        var tip = new StringBuilder();
        RegionActionAvailable(panel, code, tip);
        return tip.ToString();
    }

    public static void RefreshRegionActionButtons(RegionWindowController panel)
    {
        if (!ChineseHud() || panel.neighbor || panel.region < 0 || panel.region > 5) return;
        foreach (var button in panel.buttons) {
            if (!button) continue;
            var receiver = button.GetComponent<GenericButtonPressScript>();
            if (!receiver || receiver.controller != panel) continue;
            int code = receiver.num;
            if (!(panel.region == 5 ? code >= 30 && code <= 41 : code >= 7 && code <= 18)) continue;
            bool enabled = RegionActionAvailable(panel, code, null);
            if (button.active != enabled) {
                if (!enabled) button.SetMode(false);
                button.Active(enabled);
            }
        }
    }

    public static Color RegionProjectHoverInk(Color native, SimpleButtonScript button)
    {
        var receiver = button.GetComponent<GenericButtonPressScript>();
        if (receiver && receiver.num >= 101 && receiver.num <= 108 &&
            receiver.controller is RegionWindowController && ChineseHud())
            return new Color32(20, 54, 99, 255);
        return native;
    }
}
