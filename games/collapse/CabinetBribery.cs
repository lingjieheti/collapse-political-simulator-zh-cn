using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

internal static class CabinetBribery
{
    private const int RequiredCohesion = 51;
    private const BindingFlags Access = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private static readonly Type Controller = typeof(MinistrySelectController);
    private static readonly FieldInfo Mode = Controller.GetField("mode", Access);
    private static readonly FieldInfo Stage = Controller.GetField("stage", Access);
    private static readonly FieldInfo CoalitionStage = Controller.GetField("coalitionStage", Access);
    private static readonly MethodInfo Repaint = Controller.GetMethod("RepaintCoalition", Access);

    private static MinistrySelectController owner;
    private static GameState currentGame;
    private static int player;
    private static GameObject root;
    private static Button button;
    private static Text caption;
    private static Text status;
    private static int language;
    private static int offeredVotes;
    private static int reservedVotes;
    private static int paid;

    private static GameState Negotiation(MinistrySelectController panel)
    {
        if (panel == null || GlobalScript.inst == null ||
            (MinistrySelectController.MissionMode)Mode.GetValue(panel) != MinistrySelectController.MissionMode.Coalition ||
            (int)Stage.GetValue(panel) != 0 || (int)CoalitionStage.GetValue(panel) != 0) return null;
        var game = GlobalScript.inst.gameState;
        return game != null && game.deputies[(int)game.party] > 0 ? game : null;
    }

    private static bool IsCurrent(MinistrySelectController panel, GameState game)
    {
        return panel == owner && game != null && ReferenceEquals(game, currentGame) && (int)game.party == player;
    }

    private static int MissingVotes(GameState game, int supporting)
    {
        int seats = 0;
        foreach (int count in game.deputies) seats += count;
        return Math.Max(0, (seats * 51 + 99) / 100 - supporting);
    }

    internal static int WithReservedVotes(int supporting, MinistrySelectController panel)
    {
        if (panel != owner || reservedVotes == 0) return supporting;
        var game = Negotiation(panel);
        // Only honor a reservation for the original shortfall, while it is affordable.
        // The game's majority and cohesion checks both still run at confirmation.
        if (!IsCurrent(panel, game) || reservedVotes != MissingVotes(game, supporting) ||
            (long)reservedVotes * LegislativeBribery.Price > game.parties[player].money)
        {
            reservedVotes = 0;
            return supporting;
        }
        return supporting + reservedVotes;
    }

    internal static void Refresh(MinistrySelectController panel, int supporting, int cohesion)
    {
        var game = Negotiation(panel);
        if (game == null) return;
        if (!IsCurrent(panel, game) || root == null) CreateMenu(panel, game);
        int missing = MissingVotes(game, supporting - reservedVotes);
        bool affordable = (long)missing * LegislativeBribery.Price <= game.parties[player].money;
        offeredVotes = cohesion >= RequiredCohesion && affordable ? missing : 0;
        button.interactable = reservedVotes > 0 || offeredVotes > 0;
        caption.text = reservedVotes > 0 ? Wording("撤回补票", "Cancel reservation", "Отменить подкуп")
            : Wording("贿赂补票", "Bribe for votes", "Подкупить голоса");
        if (missing == 0)
            status.text = Wording("议席已达标", "Enough seats", "Голосов достаточно");
        else if (cohesion < RequiredCohesion)
            status.text = Wording("联盟凝聚力未达 51\n补票只增加支持议席", "Cohesion must reach 51\nBribes only add votes",
                "Сплочённость ниже 51\nПодкуп даёт только голоса");
        else
        {
            string quote = reservedVotes > 0 ? Wording("已预约 {0} 票 · {1} 党费", "{0} votes reserved · {1}", "Резерв: {0} гол. · {1}")
                : Wording("补 {0} 票 · {1} 党费", "{0} votes · {1}", "{0} гол. · {1}");
            string terms = affordable ? Wording("组建政府时扣费", "Paid when the cabinet forms", "Оплата при формировании")
                : Wording("本党资金不足", "Insufficient party funds", "Мало партийных средств");
            status.text = string.Format(quote, missing, LegislativeBribeMenu.Cash((long)missing * LegislativeBribery.Price)) + "\n" + terms;
        }
        if (!root.activeSelf) root.SetActive(true);
    }

    private static void ToggleReservation()
    {
        var game = Negotiation(owner);
        if (!IsCurrent(owner, game)) return;
        if (reservedVotes > 0) reservedVotes = 0;
        else if (offeredVotes > 0 && (long)offeredVotes * LegislativeBribery.Price <= game.parties[player].money)
            reservedVotes = offeredVotes;
        Repaint.Invoke(owner, null);
    }

    internal static void RefreshAfterAttempt(MinistrySelectController panel)
    {
        // A failed confirmation can discard a stale reservation. Refresh the quote
        // and the main confirmation button while the player is still negotiating.
        if (IsCurrent(panel, Negotiation(panel))) Repaint.Invoke(panel, null);
    }

    internal static void ClearReservation(MinistrySelectController panel)
    {
        if (panel == owner) reservedVotes = 0;
    }

    internal static void ChargeAfterFormation(MinistrySelectController panel)
    {
        if (panel != owner || reservedVotes == 0) return;
        // The native checks just used WithReservedVotes; ApplyFormation does not change party funds.
        paid = reservedVotes * LegislativeBribery.Price;
        currentGame.parties[player].money -= paid;
        reservedVotes = 0;
    }

    internal static void CloseNegotiation(MinistrySelectController panel)
    {
        if (panel != owner || root == null) return;
        reservedVotes = offeredVotes = 0;
        button.gameObject.SetActive(false);
        if (paid == 0) root.SetActive(false);
        else status.text = string.Format(Wording("组阁贿赂支出\n{0} 党费", "Cabinet bribes paid\n{0} party funds",
            "Подкуп при формировании\nРасход: {0}"), LegislativeBribeMenu.Cash(paid));
    }

    private static void CreateMenu(MinistrySelectController panel, GameState game)
    {
        if (root != null) UnityEngine.Object.Destroy(root);
        owner = panel;
        currentGame = game;
        player = (int)game.party;
        offeredVotes = reservedVotes = paid = 0;
        language = LegislativeBribeMenu.InterfaceLanguage();
        root = LegislativeBribeMenu.CreateCanvas(panel.gameObject.scene, "CabinetBribeCanvas");
        Font font = LegislativeBribeMenu.GetFont(panel.actions, language);
        Transform parent = root.transform;
        button = LegislativeBribeMenu.AddButton(
            LegislativeBribeMenu.Box("CabinetBribeButton", parent, .85f, .06f, .98f, .126f),
            font, "", ToggleReservation, out caption, 18);
        status = LegislativeBribeMenu.Label(
            LegislativeBribeMenu.Box("CabinetBribeStatus", parent, .845f, .136f, .985f, .226f),
            font, "", 16, TextAnchor.MiddleCenter);
    }

    private static string Wording(string chinese, string english, string russian)
    {
        return language == 1 ? chinese : language == 2 ? russian : english;
    }
}
