using UnityEngine;

internal static partial class SaveNameLayout
{
    // The flag sprite and the full title share a native selector. Several
    // countries change their official name after political events.
    public static string NeighbourTitle(RegionWindowController panel, int index)
    {
        if (!ChineseHud() || !panel || !GlobalScript.inst || index < 0 || index > 7) return null;
        var state = GlobalScript.inst.gameState;
        if (state == null || state.neighbors == null || index >= state.neighbors.Length ||
            state.neighbors[index] == null) return null;
        var rows = LanguageManager.inst.gui_text;
        int row = 2179 + panel.GetNeigboursName(index);
        if (rows != null && row >= 0 && row < rows.Length && !string.IsNullOrWhiteSpace(rows[row])) {
            // These official names contain no word spaces. The pack inserts
            // optional wrap spaces for narrower, multi-line controls.
            return rows[row].Replace(" ", "").Trim();
        }
        // A partially loaded table can still identify a known neighbour. A
        // short name avoids guessing its current constitution.
        switch (index) {
            case 0: return "白罗斯";
            case 1: return "波兰";
            case 2: return "斯洛伐克";
            case 3: return "匈牙利";
            case 4: return "罗马尼亚";
            case 5: return "摩尔多瓦";
            case 6: return "乌克兰";
            default: return "俄罗斯";
        }
    }

    public static bool ShowNeighbourTitle(MapControllerScript map, int index)
    {
        string title = NeighbourTitle(map.regionWindowController, index);
        if (title == null || !PopUpWindowManager.inst) return false;
        var country = GlobalScript.inst.gameState.neighbors[index];
        var rows = LanguageManager.inst.gui_text;
        if (country.inSSG && rows != null && rows.Length > 2606 && !string.IsNullOrWhiteSpace(rows[2606]))
            title += "\n\n" + string.Format(rows[2606], '\n');
        if (country.inOMES && rows != null && rows.Length > 2607 && !string.IsNullOrWhiteSpace(rows[2607]))
            title += "\n\n" + string.Format(rows[2607], '\n');
        PopUpWindowManager.inst.Show(title);
        return true;
    }

    public static string SpecialRegionTitle()
    {
        if (!ChineseHud() || !GlobalScript.inst) return null;
        var state = GlobalScript.inst.gameState;
        if (state == null || state.dmz == null || state.dmz.array == null || state.dmz.array.Length <= 6)
            return null;
        var rows = LanguageManager.inst.gui_text;
        int status = state.dmz[6];
        if (status >= 0 && status <= 2 && rows != null && rows.Length > 194 + status &&
            !string.IsNullOrWhiteSpace(rows[194 + status]))
            return rows[194 + status].Replace(" ", "").Trim();
        return LanguageManager.inst.useOldNames ? "小共和国" : "萨莱蒂";
    }

    public static bool ShowSpecialRegion(int index, bool neighbour)
    {
        if (neighbour || index != 5 || !PopUpWindowManager.inst) return false;
        var title = SpecialRegionTitle();
        if (title == null) return false;
        PopUpWindowManager.inst.Show(title);
        return true;
    }

    public static void FitDomesticRegionStats(RegionWindowController panel, ref float[] original)
    {
        if (panel.neighbor || panel.region < 0 || panel.region > 5 || !ChineseHud()) {
            if (original != null) {
                panel.regime.characterSize = original[0];
                panel.agression.characterSize = original[1];
                panel.loyalty.characterSize = original[2];
                original = null;
            }
            return;
        }
        if (!panel.regime || !panel.agression || !panel.loyalty) return;
        // The native tooltip maps every value >= 100 to "no regional focus".
        // Its label, however, adds one to the sentinel just like a real choice.
        if (panel.region < 5 && GlobalScript.inst.gameState.regions[panel.region].data[7] >= 100)
            panel.loyalty.text = "未选";
        var labels = new[] { panel.regime, panel.agression, panel.loyalty };
        if (original == null)
            original = new[] { labels[0].characterSize, labels[1].characterSize, labels[2].characterSize };
        float cell = Mathf.Min(Mathf.Abs(labels[0].transform.position.x - labels[1].transform.position.x),
                               Mathf.Abs(labels[1].transform.position.x - labels[2].transform.position.x));
        if (cell <= 0f) return;
        float ratio = 1f;
        for (int i = 0; i < labels.Length; ++i) {
            labels[i].characterSize = original[i];
            var renderer = labels[i].GetComponent<Renderer>();
            if (!renderer.enabled || !labels[i].gameObject.activeInHierarchy) continue;
            float width = renderer.bounds.size.x;
            if (width > 0f) ratio = Mathf.Min(ratio, 0.84f * cell / width);
        }
        for (int i = 0; i < labels.Length; ++i) labels[i].characterSize = original[i] * ratio;
    }

    public static string NeighbourFlagTitle(string description, RegionWindowController panel)
    {
        string title = NeighbourTitle(panel, panel.region);
        if (title == null) return description;
        if (string.IsNullOrEmpty(description)) return title;
        int newline = description.IndexOf('\n');
        return newline < 0 ? title : title + description.Substring(newline);
    }

    public static string NeighbourBadgeTitle(string description, MembershipBadgeHover badge)
    {
        var panel = badge.GetComponentInParent<RegionWindowController>();
        if (!panel || !panel.neighbor) return description;
        string title = NeighbourTitle(panel, panel.region);
        return title == null ? description : title + "\n\n" + description;
    }

    public static string DiplomacyGroupTip(string native, int tab)
    {
        if (!ChineseHud()) return native;
        if (tab == 0)
            return string.IsNullOrEmpty(native) ? "独立国家联合体（独联体）" : "独立国家联合体（独联体）\n\n" + native;
        if (tab == 1)
            return "维谢格拉德集团\n\n可在此查看中欧自贸协定、和平伙伴计划等外交行动。";
        return native;
    }

    public static void DrawNeighbourTitle(RegionWindowController panel, int index)
    {
        const string objectName = "ChineseNeighbourTitle";
        var existing = panel.transform.Find(objectName);
        bool domestic = index < 0 && !panel.neighbor && panel.region >= 0 && panel.region < 5 && ChineseHud();
        string title = domestic ? LanguageManager.inst.GetRegionName(panel.region) :
            (index < 0 && !panel.neighbor && panel.region == 5 ? SpecialRegionTitle() : NeighbourTitle(panel, index));
        if (title == null) {
            if (existing) existing.gameObject.SetActive(false);
            return;
        }
        var frame = panel.GetComponent<SpriteRenderer>();
        var sample = panel.regime;
        if (!frame || !sample || !sample.font || !panel.spriteRenderer) return;
        var label = existing ? existing.GetComponent<TextMesh>() : null;
        if (!label) {
            var child = new GameObject(objectName);
            child.transform.SetParent(panel.transform, false);
            child.layer = panel.gameObject.layer;
            label = child.AddComponent<TextMesh>();
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = new Color32(99, 49, 59, 255);
            label.fontSize = 64;
        }
        label.gameObject.SetActive(true);
        label.font = sample.font;
        var ink = label.GetComponent<Renderer>();
        ink.sharedMaterial = sample.GetComponent<Renderer>().sharedMaterial;
        ink.sortingLayerID = frame.sortingLayerID;
        ink.sortingOrder = frame.sortingOrder + 1;
        label.text = title;
        label.characterSize = 0.1f;
        var box = frame.bounds;
        // The ordinary district panel fills its header with three buildings;
        // the thin strip above them is the only header space shared by all five.
        label.transform.position = new Vector3(box.center.x, box.max.y - box.size.y * (domestic ? 0.013f : 0.105f),
            panel.spriteRenderer.transform.position.z - 0.1f);
        var size = ink.bounds.size;
        if (size.x > 0f && size.y > 0f)
            label.characterSize *= Mathf.Min(box.size.x * 0.78f / size.x, box.size.y * (domestic ? 0.020f : 0.054f) / size.y);
    }
}
