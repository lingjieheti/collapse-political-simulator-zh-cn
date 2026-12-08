using System;
using UnityEngine;
using UnityEngine.UI;

internal static class CabinetPortfolioBribeMenu
{
    private static readonly int[] candidates = new int[13];
    private static MinistrySelectController owner;
    private static GameState game;
    private static GameObject root;
    private static Text officeName;
    private static Text position;
    private static Text quote;
    private static Text status;
    private static Text reserveLabel;
    private static Button previous;
    private static Button next;
    private static Button reserve;
    private static int language;
    private static int candidateCount;
    private static int selected = -1;
    private static string feedback;
    private static bool compact;

    internal static void Refresh(MinistrySelectController panel, int[] owners, bool oldAuction)
    {
        var current = GlobalScript.inst == null ? null : GlobalScript.inst.gameState;
        if (panel == null || current == null || owners == null || current.deputies[(int)current.party] <= 0)
        {
            Hide(panel);
            return;
        }

        if (panel != owner || root == null || current != game || compact != oldAuction)
            CreateMenu(panel, current, oldAuction);

        int player = (int)current.party;
        int previousOffice = selected < 0 ? -1 : candidates[selected];
        candidateCount = 0;
        int lastOffice = Math.Min(candidates.Length, Math.Min(owners.Length, current.ministers.Length) - 1);
        for (int office = 1; office <= lastOffice; office++)
        {
            int party = owners[office];
            if (party != player && (uint)party < (uint)current.parties.Length && CabinetPortfolioBribery.PriceFor(office) > 0)
                candidates[candidateCount++] = office;
        }

        selected = Array.IndexOf(candidates, previousOffice, 0, candidateCount);
        if (selected < 0)
        {
            feedback = null;
            int reserved = CabinetPortfolioBribery.ReservedOffice(panel);
            selected = Array.IndexOf(candidates, reserved, 0, candidateCount);
            if (selected < 0 && candidateCount > 0) selected = 0;
        }

        Paint();
        if (!root.activeSelf) root.SetActive(true);
    }

    internal static void Hide(MinistrySelectController panel)
    {
        if (panel == owner && root != null) root.SetActive(false);
    }

    private static void CreateMenu(MinistrySelectController panel, GameState current, bool oldAuction)
    {
        if (root != null) UnityEngine.Object.Destroy(root);
        owner = panel;
        game = current;
        compact = oldAuction;
        selected = -1;
        language = LegislativeBribeMenu.InterfaceLanguage();
        root = LegislativeBribeMenu.CreateCanvas(panel.gameObject.scene, "CabinetPortfolioBribeCanvas");
        Font font = LegislativeBribeMenu.GetFont(panel.actions, language);
        // The old auction uses the entire right sidebar for its action log.
        var area = compact
            ? LegislativeBribeMenu.Box("CabinetPortfolioBribePanel", root.transform, .646f, .770f, .797f, .987f)
            : LegislativeBribeMenu.Box("CabinetPortfolioBribePanel", root.transform, .845f, .254f, .985f, .612f);
        if (compact)
        {
            var background = area.gameObject.AddComponent<Image>();
            background.color = new Color(.29f, .14f, .18f, 1f);
            background.raycastTarget = false;
            var border = area.gameObject.AddComponent<Outline>();
            border.effectColor = new Color(.61f, .42f, .40f, 1f);
            border.effectDistance = new Vector2(1f, 1f);
        }

        LegislativeBribeMenu.Label(LegislativeBribeMenu.Box("CabinetPortfolioBribeTitle", area, .04f, .872f, .96f, .995f),
            font, Wording("贿赂争取部门", "Bribe for a post", "Подкуп за должность"), compact ? 15 : 18, TextAnchor.MiddleCenter);
        officeName = LegislativeBribeMenu.Label(LegislativeBribeMenu.Box("CabinetPortfolioBribeOffice", area, .04f, .676f, .96f, .856f),
            font, "", compact ? 16 : 19, TextAnchor.MiddleCenter);

        Text unused;
        previous = LegislativeBribeMenu.AddButton(LegislativeBribeMenu.Box("CabinetPortfolioBribePrevious", area, .05f, .525f, .27f, .652f),
            font, "<", Previous, out unused, 18);
        position = LegislativeBribeMenu.Label(LegislativeBribeMenu.Box("CabinetPortfolioBribePosition", area, .28f, .525f, .72f, .652f),
            font, "", 15, TextAnchor.MiddleCenter);
        next = LegislativeBribeMenu.AddButton(LegislativeBribeMenu.Box("CabinetPortfolioBribeNext", area, .73f, .525f, .95f, .652f),
            font, ">", Next, out unused, 18);

        quote = LegislativeBribeMenu.Label(LegislativeBribeMenu.Box("CabinetPortfolioBribeQuote", area, .04f, .399f, .96f, .514f),
            font, "", 16, TextAnchor.MiddleCenter);
        reserve = LegislativeBribeMenu.AddButton(LegislativeBribeMenu.Box("CabinetPortfolioBribeReserve", area, .05f, .222f, .95f, .388f),
            font, "", ToggleReservation, out reserveLabel, 16);
        status = LegislativeBribeMenu.Label(LegislativeBribeMenu.Box("CabinetPortfolioBribeStatus", area, .035f, .012f, .965f, .209f),
            font, "", compact ? 13 : 15, TextAnchor.MiddleCenter);
    }

    private static void Paint()
    {
        previous.interactable = candidateCount > 1;
        next.interactable = candidateCount > 1;
        int reserved = CabinetPortfolioBribery.ReservedOffice(owner);
        if (selected < 0)
        {
            reserve.interactable = false;
            reserveLabel.text = Wording("预约部门", "Reserve post", "Забронировать");
            officeName.text = Wording("暂无可争取的部门", "No eligible posts", "Нет доступных должностей");
            position.text = quote.text = status.text = "";
            return;
        }

        int office = candidates[selected];
        int fee = CabinetPortfolioBribery.PriceFor(office);
        bool isReserved = reserved == office;
        bool affordable = fee > 0 && game.parties[(int)game.party].money >= fee;
        officeName.text = NameOf(office);
        position.text = (selected + 1) + " / " + candidateCount;
        quote.text = string.Format(Wording("{0} 党费", "{0} party funds", "{0} из кассы партии"),
            LegislativeBribeMenu.Cash(fee));
        reserve.interactable = isReserved || affordable;
        reserveLabel.text = isReserved ? Wording("取消预约", "Cancel reservation", "Отменить резерв")
            : reserved >= 0 ? Wording("改约此部门", "Change reservation", "Сменить резерв")
            : Wording("预约部门", "Reserve post", "Забронировать");
        if (!isReserved && !affordable)
            status.text = Wording("党内资金不足", "Insufficient party funds", "Мало партийных средств");
        else if (!string.IsNullOrEmpty(feedback))
            status.text = feedback;
        else if (isReserved)
            status.text = Wording("已预约\n确认预算时扣党费", "Reserved\nPaid on budget confirmation",
                "Забронировано\nОплата при утверждении бюджета");
        else if (reserved >= 0)
            status.text = string.Format(Wording("当前已预约\n{0}", "Current reservation\n{0}", "Текущий резерв\n{0}"), NameOf(reserved));
        else
            status.text = Wording("确认预算时扣党费", "Paid on budget confirmation", "Оплата при утверждении бюджета");
    }

    private static void Previous() { Move(-1); }
    private static void Next() { Move(1); }

    private static void Move(int direction)
    {
        if (root == null || !root.activeInHierarchy || candidateCount <= 1) return;
        selected = (selected + direction + candidateCount) % candidateCount;
        feedback = null;
        Paint();
    }

    private static void ToggleReservation()
    {
        if (owner == null || root == null || !root.activeInHierarchy || selected < 0 || !reserve.interactable) return;
        int office = candidates[selected];
        bool cancelling = CabinetPortfolioBribery.ReservedOffice(owner) == office;
        if (CabinetPortfolioBribery.TryReserve(owner, office))
            feedback = cancelling ? Wording("已取消预约", "Reservation cancelled", "Резерв отменён") : null;
        else
            feedback = Wording("无法更新预约", "Reservation could not be updated", "Не удалось обновить резерв");
        Paint();
    }

    private static string NameOf(int office)
    {
        var translator = LanguageManager.inst;
        string name = translator == null ? office.ToString() : translator.GetMinistryName(office).Trim();
        return language == 1 ? name.Replace(" ", "").Replace("\u200a", "") : name;
    }

    private static string Wording(string chinese, string english, string russian)
    {
        return language == 1 ? chinese : language == 2 ? russian : english;
    }
}
