using System;
using System.Reflection;
using UnityEngine;

internal static class LegislativeBribery
{
    internal const int Price = 100;
    private const BindingFlags Access = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    private static readonly Type Controller = typeof(LawsVotingController);
    private static readonly FieldInfo PlayerProposal = Controller.GetField("player_propose", Access);
    private static readonly FieldInfo FixedProposal = Controller.GetField("player_fixed_laws", Access);
    private static readonly FieldInfo Proposer = Controller.GetField("party_propose", Access);
    private static readonly FieldInfo Changes = Controller.GetField("changes_count", Access);
    private static readonly FieldInfo Voted = Controller.GetField("playerVoted", Access);
    private static readonly FieldInfo Draft = Controller.GetField("new_laws", Access);
    private static readonly MethodInfo Forecast = Controller.GetMethod("IsLawPassed", Access);
    private static readonly MethodInfo RepaintParties = Controller.GetMethod("RepaintParties", Access);
    private static readonly MethodInfo Repaint = Controller.GetMethod("RepaintDeputiesNeeded", Access, null, new[] { typeof(float) }, null);
    private static readonly MethodInfo ProposalCost = Controller.GetMethod("GrabYourThings", Access);

    private static LawsVotingController currentPanel;
    private static GameState currentGame;
    private static int[] planned;
    private static int[] nativeYes;
    private static bool charged;

    private static GameState State()
    {
        var global = GlobalScript.inst;
        return global == null ? null : global.gameState;
    }

    private static bool IsPlayerDraft(LawsVotingController panel, GameState game)
    {
        return panel != null && game != null && game.deputies[(int)game.party] > 0 &&
            (bool)PlayerProposal.GetValue(null) && !(bool)FixedProposal.GetValue(null) &&
            (int)Proposer.GetValue(null) < 0 && (int)Changes.GetValue(panel) > 0;
    }

    private static void Prepare(LawsVotingController panel, GameState game)
    {
        if (ReferenceEquals(panel, currentPanel) && ReferenceEquals(game, currentGame)) return;
        currentPanel = panel;
        currentGame = game;
        planned = new int[game.deputies.Length];
        nativeYes = new int[planned.Length];
        charged = false;
    }

    internal static bool CanPlan(LawsVotingController panel)
    {
        var game = State();
        if (!IsPlayerDraft(panel, game) || (bool)Voted.GetValue(panel)) return false;
        Prepare(panel, game);
        return !charged;
    }

    internal static int Planned(LawsVotingController panel, int party)
    {
        return planned != null && ReferenceEquals(panel, currentPanel) &&
            (uint)party < (uint)planned.Length ? planned[party] : 0;
    }

    internal static int Total(LawsVotingController panel)
    {
        if (!ReferenceEquals(panel, currentPanel) || planned == null) return 0;
        int count = 0;
        foreach (int seats in planned) count += seats;
        return count;
    }

    private static int NativeBillCost(LawsVotingController panel, GameState game)
    {
        var quote = ProposalCost.Invoke(panel, new object[] { game, true, 2 });
        return (int)quote.GetType().GetField("Item1").GetValue(quote);
    }

    internal static int Available(LawsVotingController panel, int party)
    {
        if (!CanPlan(panel)) return 0;
        var game = currentGame;
        int player = (int)game.party;
        if (party == player || (uint)party >= (uint)nativeYes.Length) return 0;
        int open = Math.Max(0, game.deputies[party] - nativeYes[party] - planned[party]);
        long availableCash = (long)game.parties[player].money - NativeBillCost(panel, game) - (long)Price * Total(panel);
        return (int)Math.Min(open, Math.Max(0L, availableCash / Price));
    }

    internal static int Plan(LawsVotingController panel, int party, int num)
    {
        int votes = Math.Min(num, Available(panel, party));
        if (votes <= 0) return 0;
        planned[party] += votes;
        RefreshForecast(panel);
        return votes;
    }

    internal static void Clear(LawsVotingController panel)
    {
        if (!CanPlan(panel)) return;
        Array.Clear(planned, 0, planned.Length);
        RefreshForecast(panel);
    }

    private static void RefreshForecast(LawsVotingController panel)
    {
        // The native forecast can touch the ally relationship during vote counting.
        // A preview requested by this menu must leave that relationship untouched.
        var ally = currentGame.ourcoalition.data;
        int relationship = ally[0];
        try
        {
            RepaintParties.Invoke(panel, null);
            float share = (float)Forecast.Invoke(panel, new object[] { currentGame });
            Repaint.Invoke(panel, new object[] { share });
        }
        finally { ally[0] = relationship; }
    }

    internal static int AddPaidVotes(int yes, LawsVotingController panel, GameState game, int party)
    {
        if (!IsPlayerDraft(panel, game) || party == (int)game.party) return yes;
        Prepare(panel, game);
        int total = game.deputies[party];
        nativeYes[party] = Math.Max(0, Math.Min(total, yes));
        return yes + Math.Min(planned[party], total - nativeYes[party]);
    }

    internal static bool BeforeButton(LawsVotingController panel, int button)
    {
        if (LegislativeBribeMenu.SuppressNativeInput(panel)) return false;
        if (ReferenceEquals(panel, currentPanel) && charged && button == 2) return false;
        if (Total(panel) == 0 || charged) return true;
        if (button == 5 || button >= 100 && button <= 106)
            Array.Clear(planned, 0, planned.Length);
        else if (button >= 1000 && button < 20000)
        {
            var draft = (int[])Draft.GetValue(null);
            int option = button - 1000;
            int law = option / 10;
            if ((uint)law < (uint)draft.Length && draft[law] != option % 10)
                Array.Clear(planned, 0, planned.Length);
        }
        return true;
    }

    internal static bool PayForSubmission(LawsVotingController panel)
    {
        if (!CanPlan(panel) || Total(panel) == 0) return true;
        var game = currentGame;
        var party = game.parties[(int)game.party];
        int total = Total(panel) * Price;
        if ((long)party.money < (long)total + NativeBillCost(panel, game))
        {
            if (PopUpWindowManager.inst != null)
            {
                var title = LanguageManager.inst == null ? null : LanguageManager.inst.gui_text[0];
                bool chinese = !string.IsNullOrEmpty(title) && title[0] >= '\u3400' && title[0] <= '\u9fff';
                PopUpWindowManager.inst.Show(chinese ? "党内资金不足。请减少预订票数。" :
                    "Insufficient party funds. Reduce the number of reserved votes.");
            }
            return false;
        }

        party.money -= total;
        charged = true;
        return true;
    }
}
