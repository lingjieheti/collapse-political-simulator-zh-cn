using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class LegislativeBribeMenu
{
    private const int PartyCount = 7;
    private const int BatchVotes = 10;
    private static LawsVotingController owner;
    private static GameObject root;
    private static RectTransform launcher;
    private static RectTransform body;
    private static Text launcherLabel;
    private static Button block;
    private static Text blockLabel;
    private static Text blockStatus;
    private static Button legislationSetting;
    private static Text legislationSettingLabel;
    private static Text legislationSettingStatus;
    private static Text summary;
    private static Text targetLabel;
    private static Button[] partyButtons;
    private static Text[] partyLabels;
    private static Image[] partyPlates;
    private static Button one;
    private static Button batch;
    private static Text batchLabel;
    private static Button clearParty;
    private static Button clear;
    private static int target;
    private static int language;
    private static Font fallbackFont;

    internal static void Attach(LawsVotingController panel)
    {
        if (panel == null || (owner == panel && root != null)) return;
        if (root != null) UnityEngine.Object.Destroy(root);
        owner = panel;
        target = -1;
        language = InterfaceLanguage();
        root = CreateCanvas(panel.gameObject.scene, "LegislativeBribeCanvas");
        Font font = GetFont(panel.playerStat, language);

        // Leave the native party rows and the balance card fully visible.
        launcher = Box("OpenBribeMenu", root.transform, .203f, .681f, .308f, .737f);
        AddButton(launcher, font, Wording("贿赂议员", "Bribe votes", "Подкуп"), Toggle, out launcherLabel, 17);
        OppositionBribery.Reset(panel);
        block = AddButton(Box("OppositionBlockButton", root.transform, .203f, .681f, .308f, .737f),
            font, "", ToggleBlock, out blockLabel, 17);
        blockStatus = Label(Box("OppositionBlockStatus", root.transform, .203f, .605f, .308f, .677f),
            font, "", 14, TextAnchor.MiddleCenter);

        // This slot stays clear even when the bribe panel is open.
        legislationSetting = AddButton(Box("BlockOtherPartyLegislation", root.transform, .203f, .032f, .308f, .122f),
            font, "", ToggleLegislationSetting, out legislationSettingLabel, 16);
        legislationSettingStatus = Label(Box("PartyLegislationSettingStatus", root.transform, .203f, .128f, .308f, .197f),
            font, "", 15, TextAnchor.MiddleCenter);

        body = Box("LegislativeBribePanel", root.transform, .199f, .135f, .466f, .672f);
        AddImage(body.gameObject, new Color(.19f, .10f, .13f, .995f), true);
        Label(Box("Title", body, .055f, .886f, .7f, .982f), font,
            Wording("贿赂议员", "Bribe votes", "Подкуп депутатов"), 21, TextAnchor.MiddleLeft);
        Text spare;
        AddButton(Box("Close", body, .815f, .9f, .951f, .978f), font, "×", Toggle, out spare, 22);
        Label(Box("Terms", body, .055f, .801f, .947f, .887f), font,
            Wording("每票 {0}　提交表决时扣党内资金", "{0} per vote · paid when submitted", "{0} за голос · оплата при подаче")
                .Replace("{0}", Cash(LegislativeBribery.Price)), 15, TextAnchor.MiddleLeft);

        partyButtons = new Button[PartyCount];
        partyLabels = new Text[PartyCount];
        partyPlates = new Image[PartyCount];
        AddParties(font);
        targetLabel = Label(Box("SelectedParty", body, .055f, .184f, .947f, .246f), font, "", 15, TextAnchor.MiddleLeft);
        one = AddButton(Box("PlanOne", body, .055f, .098f, .25f, .175f), font,
            Wording("加 1 票", "Add 1", "+1 голос"), AddOne, out spare, 15);
        batch = AddButton(Box("PlanBatch", body, .27f, .098f, .465f, .175f), font,
            "", AddBatch, out batchLabel, 15);
        clearParty = AddButton(Box("ClearPartyBribes", body, .485f, .098f, .717f, .175f), font,
            Wording("撤回该党", "Clear party", "Снять у партии"), ClearSelectedParty, out spare, 15);
        clear = AddButton(Box("ClearBribes", body, .737f, .098f, .947f, .175f), font,
            Wording("清空", "Clear", "Очистить"), Clear, out spare, 15);
        summary = Label(Box("Summary", body, .055f, .014f, .947f, .088f), font, "", 15, TextAnchor.MiddleLeft);
        body.gameObject.SetActive(false);
        CompactVotingLabels(panel);
        Refresh(panel);
    }

    private static void AddParties(Font font)
    {
        var callbacks = new UnityAction[] { Pick0, Pick1, Pick2, Pick3, Pick4, Pick5, Pick6 };
        int player = (int)GlobalScript.inst.gameState.party;
        int row = 0;
        for (int party = 0; party < PartyCount; party++)
        {
            if (party == player) continue;
            float top = .797f - .090f * row++;
            var rect = Box("BribeParty" + party, body, .055f, top - .078f, .947f, top);
            partyButtons[party] = AddButton(rect, font, "", callbacks[party], out partyLabels[party], 15);
            partyPlates[party] = partyButtons[party].image;
        }
    }

    internal static void Refresh(LawsVotingController panel)
    {
        if (panel == null || owner != panel || root == null) return;
        bool canPlan = LegislativeBribery.CanPlan(panel);
        bool canBlock = OppositionBribery.CanOffer(panel);
        launcher.gameObject.SetActive(canPlan);
        if (!canPlan) body.gameObject.SetActive(false);
        block.gameObject.SetActive(canBlock);
        blockStatus.gameObject.SetActive(canBlock);
        RefreshLegislationSetting();
        if (!root.activeSelf) root.SetActive(true);
        if (canBlock) RefreshBlock(panel);
        if (!canPlan) return;
        int total = LegislativeBribery.Total(panel);
        launcherLabel.text = total > 0
            ? string.Format(Wording("贿赂{0}票 · {1}", "{0} votes · {1}", "{0} гол. · {1}"),
                total, Cash((long)total * LegislativeBribery.Price))
            : Wording("贿赂议员", "Bribe votes", "Подкуп");
        if (!body.gameObject.activeSelf) return;

        var native = GlobalScript.inst.gameState;
        int remaining = LegislativeBribery.RemainingCash(panel);
        int affordable = remaining / LegislativeBribery.Price;
        int available = 0;
        for (int party = 0; party < PartyCount; party++)
        {
            if (partyButtons[party] == null) continue;
            bool seated = native.deputies[party] > 0;
            int planned = LegislativeBribery.Planned(panel, party);
            int open = LegislativeBribery.UnreservedSeats(panel, party);
            int left = Mathf.Min(open, affordable);
            partyButtons[party].interactable = seated;
            partyPlates[party].color = party == target ? ColorSelected() : ColorButton();
            partyLabels[party].text = PartyName(party) + "　" + PartyStatus(seated, planned, open, left);
            if (party == target) available = left;
        }
        targetLabel.text = target < 0
            ? Wording("点击党名或左侧党徽切换", "Select a party name or emblem", "Выберите название или эмблему")
            : PartyName(target);
        one.interactable = available > 0;
        batch.interactable = available > 1;
        int bulk = Mathf.Max(1, Mathf.Min(BatchVotes, available));
        batchLabel.text = string.Format(Wording("加 {0} 票", "Add {0}", "+{0} голосов"), bulk);
        clearParty.interactable = target >= 0 && LegislativeBribery.Planned(panel, target) > 0;
        clear.interactable = total > 0;
        summary.text = string.Format(Wording("已选 {0} 票 · 共 {1} · 扣除提案费后可用 {2}",
            "{0} votes · total {1} · {2} left after bill cost",
            "Голосов: {0} · итого {1} · после взноса {2}"), total, Cash((long)total * LegislativeBribery.Price), Cash(remaining));
    }

    private static void ToggleBlock()
    {
        if (PopUpWindowManager.inst != null) PopUpWindowManager.inst.Hide();
        OppositionBribery.Toggle(owner);
    }

    private static void ToggleLegislationSetting()
    {
        if (owner == null || legislationSetting == null || !legislationSetting.gameObject.activeInHierarchy ||
            (owner.messageManager != null && owner.messageManager.is_showed)) return;
        if (PopUpWindowManager.inst != null) PopUpWindowManager.inst.Hide();
        PartyLegislationSettings.Enabled = !PartyLegislationSettings.Enabled;
    }

    internal static void RefreshAfterLegislationSettingChange()
    {
        if (owner == null || root == null || legislationSetting == null) return;
        OppositionBribery.OnSettingChanged(owner);
        Refresh(owner);
    }

    private static void RefreshLegislationSetting()
    {
        if (owner == null || legislationSetting == null) return;
        bool visible = owner.messageManager == null || !owner.messageManager.is_showed;
        bool blocked = OppositionBribery.WasBlocked(owner);
        legislationSetting.gameObject.SetActive(visible);
        legislationSettingStatus.gameObject.SetActive(visible && (blocked || OppositionBribery.IsBlocked(owner)));
        if (!visible) return;

        legislationSettingStatus.text = blocked
            ? Wording("本案已被设置阻止", "Bill blocked by setting", "Законопроект\nзаблокирован настройкой")
            : Wording("本案将按未通过结算", "Current bill will fail", "Этот законопроект\nне будет принят");
        bool enabled = PartyLegislationSettings.Enabled;
        string state = enabled ? Wording("开", "On", "Вкл.") : Wording("关", "Off", "Выкл.");
        legislationSettingLabel.text = string.Format(Wording("禁止其他政党立法\n状态：{0}",
            "Block other parties'\nbills: {0}", "Запретить законы\nдругих партий: {0}"), state);
        legislationSetting.image.color = enabled ? ColorSelected() : ColorButton();
    }

    private static void RefreshBlock(LawsVotingController panel)
    {
        int needed = OppositionBribery.Quote(panel);
        int reserved = OppositionBribery.Reserved;
        bool affordable = OppositionBribery.CanAfford(needed);
        blockLabel.text = reserved > 0 ? Wording("撤回阻止预约", "Cancel reservation", "Отменить резерв")
            : Wording("贿赂阻止", "Bribe to block", "Заблокировать подкупом");
        block.interactable = reserved > 0 || affordable;
        if (reserved > 0 && (needed != reserved || !affordable))
            blockStatus.text = Wording("报价已变化\n请重新预约", "Quote changed\nReserve again", "Оценка изменилась\nПовторите резерв");
        else if (needed == OppositionBribery.AlreadyVetoed)
            blockStatus.text = Wording("预计总统会否决\n可直接投反对", "Presidential veto expected\nVote against", "Ожидается вето\nГолосуйте против");
        else if (needed == OppositionBribery.NotEnoughVotes)
            blockStatus.text = Wording("可争取的票数不足", "Too few votes available", "Не хватает доступных голосов");
        else if (needed == 0)
            blockStatus.text = Wording("直接投反对即可\n无需花费党费", "Voting against is enough", "Достаточно проголосовать против");
        else
        {
            string quote = reserved > 0 ? Wording("已预约 {0} 票 · {1}", "{0} reserved · {1}", "Резерв: {0} гол. · {1}")
                : Wording("改投 {0} 票 · {1} 党费", "Flip {0} votes · {1}", "Сменить {0} гол. · {1}");
            string terms = affordable ? Wording("投反对票时扣党费", "Paid when voting against", "Оплата при голосе против")
                : Wording("党内资金不足", "Insufficient party funds", "Мало партийных средств");
            blockStatus.text = string.Format(quote, needed, Cash(OppositionBribery.Cost(needed))) + "\n" + terms;
        }
    }

    private static string PartyStatus(bool seated, int planned, int open, int available)
    {
        if (!seated) return Wording("无议席", "No seats", "Нет мест");
        if (open == 0 && planned == 0) return Wording("已全赞成", "All in favor", "Все за");
        string left = open == 0 ? Wording("席位已满", "No votes left", "Нет голосов")
            : available == 0 ? Wording("余额不足", "Low funds", "Мало средств")
            : string.Format(Wording("可加 {0}", "{0} more", "ещё {0}"), available);
        return string.Format(Wording("已选 {0} · {1}", "{0} set · {1}", "{0} выбрано · {1}"), planned, left);
    }

    internal static bool SelectPartyCard(LawsVotingController panel, int party)
    {
        if (panel == null || owner != panel || root == null || !root.activeInHierarchy ||
            partyButtons[party] == null || !LegislativeBribery.CanPlan(panel)) return false;
        if (!body.gameObject.activeSelf)
        {
            if (LegislativeBribery.Total(panel) == 0 || LegislativeBribery.CanToggleEvidence(panel, party)) return false;
            SetBodyVisible(true);
        }

        Pick(party);
        return true;
    }

    internal static bool SuppressNativeInput(LawsVotingController panel)
    {
        if (owner != panel || root == null || !root.activeInHierarchy) return false;
        Vector3 mouse = Input.mousePosition;
        return launcher.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(launcher, mouse) ||
            body.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(body, mouse) ||
            block.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)block.transform, mouse) ||
            legislationSetting.gameObject.activeSelf &&
                RectTransformUtility.RectangleContainsScreenPoint((RectTransform)legislationSetting.transform, mouse);
    }

    internal static bool SuppressNativeHover(LawsVotingController panel, int button)
    {
        return SuppressNativeInput(panel) || (owner == panel && root != null && root.activeInHierarchy &&
            body.gameObject.activeSelf && button >= 100 && button < 100 + PartyCount);
    }

    private static void Toggle()
    {
        if (owner == null || !LegislativeBribery.CanPlan(owner)) return;
        SetBodyVisible(!body.gameObject.activeSelf);
        Refresh(owner);
    }

    private static void SetBodyVisible(bool visible)
    {
        if (visible && PopUpWindowManager.inst != null) PopUpWindowManager.inst.Hide();
        body.gameObject.SetActive(visible);
    }

    internal static void CompactVotingLabels(LawsVotingController panel)
    {
        if (owner != panel || language != 1) return;
        CompactLabel(panel.playerStat);
        CompactLabel(panel.deputies);
        CompactLabel(panel.support_change);
        CompactLabel(panel.result);
        foreach (var label in panel.laws_names) CompactLabel(label);
        foreach (var label in panel.laws_states) CompactLabel(label);
    }

    internal static void PaintFinalResult(LawsVotingController panel)
    {
        if (language == 1)
        {
            // The tally text shares the pie chart's hidden parent after voting.
            const string resultHeading = "表决已结束\n";
            if (panel.deputies != null && panel.result != null &&
                panel.deputies.text.StartsWith(resultHeading, System.StringComparison.Ordinal))
                panel.result.text = panel.deputies.text.Substring(resultHeading.Length) + "\n" + panel.result.text;

            string waiting = LanguageManager.inst.gui_text[2445];
            foreach (var badge in panel.parties)
                if (badge != null && badge.text == waiting)
                    badge.text = "已表决";
        }

        var balance = panel.playerStat;
        long paid = LegislativeBribery.PaidCash(panel) + OppositionBribery.PaidCash(panel);
        if (balance != null && paid > 0)
            balance.text += "\n" + Wording("贿赂支出：", "Bribes paid: ", "Подкуп: ") + Cash(paid);
        CompactVotingLabels(panel);
    }

    private static void CompactLabel(TextMesh label)
    {
        if (label == null || string.IsNullOrEmpty(label.text)) return;
        string text = label.text;
        StringBuilder compact = null;
        for (int i = 1; i < text.Length - 1; i++)
        {
            if ((text[i] != ' ' && text[i] != '\u200a') ||
                !IsChinese(text[i - 1]) || !IsChinese(text[i + 1]))
            {
                if (compact != null) compact.Append(text[i]);
                continue;
            }
            if (compact == null) compact = new StringBuilder(text.Length).Append(text, 0, i);
        }
        if (compact != null) label.text = compact.Append(text[text.Length - 1]).ToString();
    }

    private static bool IsChinese(char c)
    {
        return (c >= '\u3400' && c <= '\u9fff') || "，。；：！？、（）".IndexOf(c) >= 0;
    }

    private static void Pick0() { Pick(0); }
    private static void Pick1() { Pick(1); }
    private static void Pick2() { Pick(2); }
    private static void Pick3() { Pick(3); }
    private static void Pick4() { Pick(4); }
    private static void Pick5() { Pick(5); }
    private static void Pick6() { Pick(6); }

    private static void Pick(int party)
    {
        target = party;
        Refresh(owner);
    }

    private static void AddOne() { Plan(1); }
    private static void AddBatch() { Plan(BatchVotes); }

    private static void Plan(int count)
    {
        if (owner == null || target < 0) return;
        LegislativeBribery.Plan(owner, target, count);
        Refresh(owner);
    }

    private static void Clear()
    {
        if (owner == null) return;
        LegislativeBribery.Clear(owner);
        Refresh(owner);
    }

    private static void ClearSelectedParty()
    {
        if (owner == null || target < 0) return;
        LegislativeBribery.ClearParty(owner, target);
        Refresh(owner);
    }

    private static string PartyName(int party)
    {
        return LanguageManager.inst.GetPartyName(party, false);
    }

    internal static string Cash(long raw)
    {
        return (raw / 10m).ToString("0.0", CultureInfo.InvariantCulture);
    }

    private static string Wording(string chinese, string english, string russian)
    {
        return language == 1 ? chinese : language == 2 ? russian : english;
    }

    internal static int InterfaceLanguage()
    {
        var manager = LanguageManager.inst;
        if (manager == null) return 0;
        if (manager.gui_text != null && manager.gui_text.Length > 1563 &&
            manager.gui_text[1563] != null && manager.gui_text[1563].StartsWith("通过", System.StringComparison.Ordinal))
            return 1;
        return (int)manager.language == 30 ? 2 : 0;
    }

    internal static Font GetFont(TextMesh nativeLabel, int language)
    {
        Font native = nativeLabel != null ? nativeLabel.font : null;
        if (native != null && (language != 1 || native.HasCharacter('贿') && native.HasCharacter('赂')))
            return native;
        if (language == 1)
        {
            if (fallbackFont == null)
                fallbackFont = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei" }, 18);
            if (fallbackFont != null) return fallbackFont;
        }
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    internal static GameObject CreateCanvas(Scene scene, string name)
    {
        EnsureEventSystem(scene);
        var item = Rectangle(name, null);
        item.SetActive(false);
        if (item.scene != scene) SceneManager.MoveGameObjectToScene(item, scene);
        var canvas = item.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scale = item.AddComponent<CanvasScaler>();
        scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution = new Vector2(1280f, 720f);
        scale.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scale.matchWidthOrHeight = 0.5f;
        item.AddComponent<GraphicRaycaster>();
        return item;
    }

    private static void EnsureEventSystem(Scene scene)
    {
        var system = EventSystem.current;
        if (system == null) system = UnityEngine.Object.FindObjectOfType<EventSystem>();
        if (system == null)
        {
            var item = new GameObject("LegislativeBribeEventSystem");
            SceneManager.MoveGameObjectToScene(item, scene);
            system = item.AddComponent<EventSystem>();
        }
        if (system.GetComponent<BaseInputModule>() == null)
            system.gameObject.AddComponent<StandaloneInputModule>();
    }

    private static GameObject Rectangle(string name, Transform parent)
    {
        var item = new GameObject(name, typeof(RectTransform));
        if (parent != null) item.transform.SetParent(parent, false);
        return item;
    }

    internal static RectTransform Box(string name, Transform parent, float x, float y, float right, float top)
    {
        var rect = (RectTransform)Rectangle(name, parent).transform;
        rect.anchorMin = new Vector2(x, y);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static Image AddImage(GameObject item, Color color, bool hit)
    {
        var image = item.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = hit;
        return image;
    }

    private static Color ColorButton()
    {
        return new Color(.44f, .23f, .27f, 1f);
    }

    private static Color ColorSelected()
    {
        return new Color(.56f, .27f, .21f, 1f);
    }

    internal static Button AddButton(RectTransform rect, Font font, string title, UnityAction onClick, out Text text, int size)
    {
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = AddImage(rect.gameObject, ColorButton(), true);
        button.onClick.AddListener(onClick);
        text = Label(Box("Label", rect, .02f, .02f, .98f, .98f), font, title, size, TextAnchor.MiddleCenter);
        return button;
    }

    internal static Text Label(RectTransform rect, Font font, string title, int size, TextAnchor anchor)
    {
        var text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 10;
        text.resizeTextMaxSize = size;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.supportRichText = false;
        text.raycastTarget = false;
        text.alignment = anchor;
        text.color = new Color(.98f, .90f, .80f, 1f);
        text.text = title;
        return text;
    }
}
