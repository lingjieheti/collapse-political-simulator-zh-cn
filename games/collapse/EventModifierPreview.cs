using System;
using System.Text.RegularExpressions;

internal static partial class SaveNameLayout
{
    internal static string EcologyEffectValue(decimal value)
    {
        return value.ToString("+0.###;−0.###;0", System.Globalization.CultureInfo.InvariantCulture);
    }

    public static bool ShowRegionalEcology(bool native, int id, int section)
    {
        return native || (section == 8 && id >= 115 && id <= 119 && ChineseHud());
    }

    public static int IndustryDisplayTier(int tier)
    {
        return tier < 0 && ChineseHud() ? 0 : tier;
    }

    public static string EcologyDescription(string template, object[] native, int[] values, int id)
    {
        if (!ChineseHud()) return String.Format(template, native);
        int raw = values[id];
        int delta = raw - 500;
        // Monthly welfare and population use integer division towards zero.
        // Small business receives a fraction of adjusted cooperative output.
        decimal cooperativeRate = delta / 100m;
        int average = 0;
        for (int i = 115; i <= 119; i++) average += values[i];
        int nationalPowerRate = (average / 5 - 500) / 150;
        return String.Format(System.Globalization.CultureInfo.InvariantCulture, template,
            raw / 10m, native[1], EcologyEffectValue(cooperativeRate * 1.5m),
            EcologyEffectValue(cooperativeRate), EcologyEffectValue((delta / 100) / 10m),
            EcologyEffectValue((delta / 150) / 10m), EcologyEffectValue((delta / 50) / 20m),
            EcologyEffectValue(cooperativeRate), EcologyEffectValue(nationalPowerRate));
    }

    // The builder routes this call to a copy of the game's name formatter.
    // Its lookups read the proposed value without writing to the real game.
    static string PreviewModifierName(LanguageManager language, int id, int proposed)
    {
        return language.GetModificatorName(id);
    }

    internal static int PreviewModifierValue(int[] original, int index, int id, int proposed)
    {
        return index == id ? proposed : original[index];
    }

    static string ProjectedDescription(LanguageManager language, int id, int[] projected)
    {
        return language.GetModificatorDesc(id);
    }

    static string BriefModifierDescription(GameState state, int id, int next, string name)
    {
        // Some native descriptions use other fields such as regions, laws or
        // vote shares. Read them as they are now; only the modifier array is projected.
        var projected = (int[])state.modifies.Clone();
        projected[id] = next;
        string lines = ProjectedDescription(LanguageManager.inst, id, projected);
        if (String.IsNullOrWhiteSpace(lines)) return "";
        string plain = Regex.Replace(lines, "</?color(?:=[^>]+)?>", "").Replace('|', '\n').Trim();
        string heading = Regex.Replace(name, "</?color(?:=[^>]+)?>", "").Trim();
        if (plain.StartsWith(heading, StringComparison.Ordinal)) plain = plain.Substring(heading.Length).TrimStart("。：.: \n".ToCharArray());
        if (plain.Length == 0 || plain.IndexOf('{') >= 0) return "";
        if (plain.Length > 240 || plain.Split('\n').Length > 9) {
            int end = Math.Min(200, plain.Length - 1);
            int pause = plain.LastIndexOfAny("\n。；".ToCharArray(), end);
            if (pause > 30) end = pause + 1;
            plain = plain.Substring(0, end).TrimEnd() + "…\n完整说明可在统计页查看。";
        }
        return "\n" + plain;
    }

    static string ReformDescription(LanguageManager language, int id, int tier)
    {
        int row = -1;
        if (id == 102 && tier >= 1 && tier <= 4) row = tier == 4 ? 1503 : 1460 + tier;
        if (id == 103 && tier >= 1 && tier <= 4) row = 1463 + tier;
        if (id == 105 && tier >= 1 && tier <= 3) row = 1470 + tier;
        if (id == 107 && tier >= 1 && tier <= 3) row = 1473 + tier;
        if (id == 108 && tier >= 1 && tier <= 4) row = 1476 + tier;
        if (id == 109 && tier >= 1 && tier <= 4) row = 1480 + tier;
        if (id == 110 && tier >= 1 && tier <= 3) row = 1484 + tier;
        if (row < 0 || language == null || language.gui_text == null || row >= language.gui_text.Length) return null;
        string raw = language.gui_text[row];
        return String.IsNullOrWhiteSpace(raw) ? null : raw.Replace("|", "\n");
    }

    static string ModifierHeading(string text)
    {
        if (String.IsNullOrWhiteSpace(text)) return null;
        string plain = Regex.Replace(text, "</?color(?:=[^>]+)?>", "");
        int end = plain.IndexOfAny("|\n".ToCharArray());
        return (end < 0 ? plain : plain.Substring(0, end)).Trim().TrimEnd("。.".ToCharArray());
    }

    internal static string LockedReformCaption(string[] entries, int reason, int eventNumber, int option, string[] hints)
    {
        if (!ChineseHud()) return entries[reason];
        string original = entries != null && reason >= 0 && reason < entries.Length ? entries[reason] : null;
        if (String.IsNullOrWhiteSpace(original)) original = "当前无法选择此项。";
        if (entries == null || option < 0 || option > 2 || hints == null || option >= hints.Length ||
            String.IsNullOrEmpty(hints[option]) || hints[option].IndexOf("一次支出", StringComparison.Ordinal) < 0)
            return original;
        int first = -1;
        if (eventNumber == 478 && reason == 2812) first = 4304;
        if (eventNumber == 479 && reason == 2818) first = 4314;
        if (eventNumber == 482 && (reason == 2818 || reason == 4339)) first = 4335;
        if (eventNumber == 485 && (reason == 2815 || reason == 4351)) first = 4352;
        if (eventNumber == 487 && reason == 2818) first = 4364;
        if (eventNumber == 488 && reason == 2815) first = 4374;
        if (eventNumber == 490 && reason == 2814 && option < 2) first = 4386;
        if (first < 0 || first + option >= entries.Length || String.IsNullOrWhiteSpace(entries[first + option])) return original;
        return entries[first + option];
    }

    static string SpecificModifierName(LanguageManager language, int id, int tier)
    {
        string row = null;
        if (id == 4 && tier >= 1 && tier <= 6) row = language.gui_text[998 + tier];
        else if (id == 36 && tier >= 1 && tier <= 4) row = language.gui_text[557 + tier];
        else if (id >= 19 && id <= 28 || id >= 32 && id <= 34)
            row = language.system_text[id + 338];
        else if (id >= 138 && id <= 140) row = language.system_text[1328 + id - 137];
        return ModifierHeading(row);
    }

    static string ModifierEffectLine(GameState state, string entry, bool detailed)
    {
        int split = 0;
        while (split < entry.Length && entry[split] >= '0' && entry[split] <= '9') ++split;
        int id;
        if (split >= entry.Length || !Int32.TryParse(entry.Substring(0, split), out id) ||
            id < 0 || id >= state.modifies.Length) return null;
        int current = state.modifies[id];
        char op = entry[split];
        int number;
        if (!Int32.TryParse(entry.Substring(op == '=' ? split + 1 : split), out number))
            number = 0;
        bool certain = op == '=' || op == '+' || op == '-';
        int next = certain ? (op == '=' ? number : current + number) : current;
        var language = LanguageManager.inst;
        if (certain && next > 0) {
            string details = ReformDescription(language, id, next);
            if (!String.IsNullOrEmpty(details))
                return (next == current ? "沿用现制，月初基础效果" : "月初基础效果") + "\n" + details;
        }
        // Several names depend on their tier. A removed modifier keeps its
        // preceding name, and an inactive potential one uses its first tier.
        int displayTier = Math.Max(1, next > 0 ? next : current);
        string name = (certain ? SpecificModifierName(language, id, displayTier) : null) ??
            PreviewModifierName(language, id, displayTier);
        if (String.IsNullOrWhiteSpace(name)) return null;
        name = name.Replace('|', ' ').Replace('\n', ' ').Trim();
        if (!certain) {
            string possibilities = "";
            if (op == '?' && entry.Length > split + 1) {
                foreach (string target in entry.Substring(split + 1).Split('/')) {
                    int candidate;
                    if (!Int32.TryParse(target, out candidate) || candidate <= 0) continue;
                    string branch = SpecificModifierName(language, id, candidate);
                    if (!String.IsNullOrWhiteSpace(branch))
                        possibilities += (possibilities.Length == 0 ? "" : "或") + branch;
                }
            }
            if (possibilities.Length > 0) return "视结算条件，可能采用：" + possibilities;
            return op == '?' ? "视结算条件而定：" + name : "将调整修正：" + (SpecificModifierName(language, id, displayTier) ?? name);
        }
        if (next <= 0) return current > 0 ? "移除修正：" + name : null;
        string title = current == next ? "维持修正：" : (current <= 0 ? "启用修正：" : "更新修正：");
        if (detailed) {
            try { return title + name + BriefModifierDescription(state, id, next, name); }
            catch (IndexOutOfRangeException) { /* Older saves can lack secondary indices. */ }
            catch (FormatException) { /* A custom translation can omit a substitution. */ }
            catch (ArgumentException) { /* Optional formats can be missing. */ }
            catch (NullReferenceException) { /* Optional data may be absent in an older scenario. */ }
        }
        return title + name;
    }

    internal static void FillEventModifierHints(GameState state, int eventNumber, int[] answers, string[] hints)
    {
        if (!ChineseHud() || state == null || state.modifies == null || answers == null || hints == null) return;
        string data = EventModifierRow(eventNumber);
        if (data == null) return;
        var rows = data.Split(';');
        for (int i = 0; i < answers.Length && i < hints.Length; ++i) {
            if (answers[i] == -1) continue;
            string extra = "";
            if (eventNumber == 487 && i == 3) {
                string current = state.modifies.Length > 108 ?
                    ModifierHeading(ReformDescription(LanguageManager.inst, 108, state.modifies[108])) : null;
                if (current != null && current.StartsWith("教育：", StringComparison.Ordinal)) current = current.Substring(3);
                extra = "暂缓改革：不扣教育部预算，继续沿用" + (String.IsNullOrEmpty(current) ? "现行学制" : current) +
                    "。今后仍可再次提出教育改革。";
            } else if ((eventNumber == 488 && i == 3) || (eventNumber == 490 && i == 2)) {
                extra = "暂缓改革：保留现行制度。今后仍可再次提出改革。";
            } else if (i == 3 && (eventNumber == 478 || eventNumber == 479 || eventNumber == 482 || eventNumber == 485)) {
                extra = "本次不扣预算，沿用现行制度。";
            } else {
                string row = rows[Math.Min(i, rows.Length - 1)];
                if (row.Length == 0) continue;
                string[] effects = row.Split(',');
                int shown = 0;
                foreach (string entry in effects) {
                    string line;
                    try { line = ModifierEffectLine(state, entry, effects.Length == 1); }
                    catch (IndexOutOfRangeException) { continue; }
                    catch (FormatException) { continue; }
                    catch (ArgumentException) { continue; }
                    catch (NullReferenceException) { continue; }
                    if (String.IsNullOrEmpty(line)) continue;
                    if (++shown == 7) { extra += "\n其余修正可在结算后到统计页查看。"; break; }
                    extra += (extra.Length == 0 ? "" : "\n") + line;
                }
            }
            if (extra.Length == 0) continue;
            string original = hints[i];
            string payer = null;
            if (eventNumber == 478) payer = "总理府";
            if (eventNumber == 479 || eventNumber == 482 || eventNumber == 487) payer = "教育部";
            if (eventNumber == 485 || eventNumber == 488) payer = "国防部";
            if (eventNumber == 490) payer = "内务部";
            if (payer != null && !String.IsNullOrWhiteSpace(original)) {
                int sign = original.LastIndexOf('-'), cost;
                if (sign >= 0 && Int32.TryParse(original.Substring(sign + 1), out cost) && cost > 0)
                    original = payer + "一次支出" + cost;
            }
            // The army recruitment gate checks the defence minister's cash but
            // originally picked the education shortfall caption. The negative
            // sign, which actually prevents the click, remains intact.
            if (eventNumber == 485 && answers[i] == -2818) answers[i] = -2815;
            hints[i] = String.IsNullOrWhiteSpace(original) ? extra : original.TrimEnd() + "\n" + extra;
        }
    }
}
