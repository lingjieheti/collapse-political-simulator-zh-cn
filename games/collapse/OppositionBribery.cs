using System;
using System.Reflection;

internal static class OppositionBribery
{
    internal const int AlreadyVetoed = -1;
    internal const int NotEnoughVotes = -2;
    private const BindingFlags Access = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    private static readonly Type Controller = typeof(LawsVotingController);
    private static readonly FieldInfo OwnProposal = Controller.GetField("player_propose", Access);
    private static readonly FieldInfo FixedProposal = Controller.GetField("player_fixed_laws", Access);
    private static readonly FieldInfo Proposer = Controller.GetField("party_propose", Access);
    private static readonly FieldInfo Draft = Controller.GetField("new_laws", Access);
    private static readonly FieldInfo Voted = Controller.GetField("playerVoted", Access);
    private static readonly FieldInfo Vote = Controller.GetField("vote", Access);
    private static readonly FieldInfo Percent = Controller.GetField("votePercent", Access);
    private static readonly MethodInfo Recalc = Controller.GetMethod("RecalcPlayerPercent", Access);
    private static readonly MethodInfo Count = Controller.GetMethod("CountYesDeputies", Access);
    private static readonly MethodInfo Supermajority = Controller.GetMethod("Is66Percent", Access);
    private static readonly MethodInfo Veto = Controller.GetMethod("VetoedByAI", Access);
    private static readonly MethodInfo PaintButtons = Controller.GetMethod("RepaintButtons", Access);
    private static readonly MethodInfo PaintParties = Controller.GetMethod("RepaintParties", Access);
    private static readonly MethodInfo Paint = Controller.GetMethod("RepaintDeputiesNeeded", Access, null, new[] { typeof(float) }, null);
    private static readonly MethodInfo Hypothetical = Controller.GetMethod("RepaintHypotheticalShare", Access);

    private static LawsVotingController owner;
    private static GameState game;
    private static int[] yesByParty;
    private static int[] boughtByParty;
    private static int reserved;
    private static int authorizedCost;
    private static int paid;
    private static bool finished;
    private static bool blockedOnResult;
    private static bool showingFlips;
    private static bool paintedReservation;

    internal static void Reset(LawsVotingController panel)
    {
        owner = panel;
        game = GlobalScript.inst.gameState;
        yesByParty = new int[game.deputies.Length];
        boughtByParty = new int[yesByParty.Length];
        reserved = authorizedCost = paid = 0;
        finished = blockedOnResult = showingFlips = paintedReservation = false;
    }

    private static bool IsOtherProposal(LawsVotingController panel)
    {
        if (panel != owner || GlobalScript.inst == null || !ReferenceEquals(GlobalScript.inst.gameState, game) ||
            (bool)OwnProposal.GetValue(null) || (bool)FixedProposal.GetValue(null)) return false;
        int proposer = (int)Proposer.GetValue(null);
        return (uint)proposer < (uint)game.deputies.Length && proposer != (int)game.party;
    }

    internal static bool BlockDailyProposal(GameState state)
    {
        return PartyLegislationSettings.Enabled && state.party_turn != (int)state.party;
    }

    internal static bool IsBlocked(LawsVotingController panel)
    {
        return PartyLegislationSettings.Enabled && !finished && IsOtherProposal(panel);
    }

    internal static void OnSettingChanged(LawsVotingController panel)
    {
        if (finished || !IsOtherProposal(panel)) return;
        if (IsBlocked(panel) && reserved != 0)
        {
            reserved = 0;
            if (paintedReservation) Hypothetical.Invoke(panel, new object[] { 0 });
        }
        PaintButtons.Invoke(panel, null);
    }

    internal static void HideRedundantVetoButton(LawsVotingController panel)
    {
        if (IsBlocked(panel)) panel.buttons[6].SetActive(false);
    }

    internal static bool WasBlocked(LawsVotingController panel)
    {
        return panel == owner && blockedOnResult;
    }

    internal static bool CanOffer(LawsVotingController panel)
    {
        if (!IsOtherProposal(panel) || finished || PartyLegislationSettings.Enabled ||
            !panel.buttons[1].activeSelf || game.deputies[(int)game.party] <= 0 ||
            panel.messageManager != null && panel.messageManager.is_showed) return false;
        var laws = (int[])Draft.GetValue(null);
        for (int i = 0; i < laws.Length; i++)
            if (laws[i] != game.laws[i]) return true;
        return false;
    }

    internal static int Quote(LawsVotingController panel)
    {
        return MeasureOpposition(panel, false);
    }

    private static int MeasureOpposition(LawsVotingController panel, bool paintReservation)
    {
        int player = (int)game.party;
        var vote = (bool[])Vote.GetValue(panel);
        var percent = (float[])Percent.GetValue(panel);
        bool oldVote = vote[player];
        bool oldVoted = (bool)Voted.GetValue(panel);
        float oldPercent = percent[player];
        var ally = game.ourcoalition.data;
        int relationship = ally[0];
        int supporting = 0, seats = 0;
        bool wasShowingFlips = showingFlips;
        showingFlips = false;
        try
        {
            // Reproduce the native final NO calculation without submitting a vote
            // or consuming any blackmail, veto resources or relationship changes.
            vote[player] = false;
            Voted.SetValue(panel, true);
            Recalc.Invoke(panel, null);
            for (int party = 0; party < yesByParty.Length; party++)
            {
                int total = game.deputies[party];
                int yes = (int)Count.Invoke(panel, new object[] { game, party });
                seats += total;
                supporting += yes;
                yesByParty[party] = party == player ? 0 : Math.Max(0, Math.Min(total, yes));
            }
            if (seats <= 0) return 0;
            float threshold = (bool)Supermajority.Invoke(panel, null) ? .66f : .501f;
            float share = (float)supporting / seats;
            if (share < threshold) return 0;
            if ((bool)Veto.Invoke(panel, new object[] { game, share, false })) return AlreadyVetoed;
            int target = supporting;
            while ((float)target / seats >= threshold) target--;
            int required = supporting - target;
            int eligible = 0;
            foreach (int yes in yesByParty) eligible += yes;
            if (eligible < required) return NotEnoughVotes;
            if (paintReservation && required == reserved && CanAfford(required))
            {
                AllocateFlips(required);
                showingFlips = paintedReservation = true;
                PaintParties.Invoke(panel, null);
                Paint.Invoke(panel, new object[] { (float)(supporting - required) / seats });
            }
            return required;
        }
        finally
        {
            showingFlips = wasShowingFlips;
            vote[player] = oldVote;
            percent[player] = oldPercent;
            Voted.SetValue(panel, oldVoted);
            ally[0] = relationship;
        }
    }

    internal static long Cost(int votes)
    {
        return (long)votes * LegislativeBribery.Price;
    }

    internal static bool CanAfford(int votes)
    {
        return votes > 0 && Cost(votes) <= game.parties[(int)game.party].money;
    }

    internal static int Reserved { get { return reserved; } }

    internal static void Toggle(LawsVotingController panel)
    {
        if (!CanOffer(panel) || (bool)Voted.GetValue(panel)) return;
        if (reserved > 0) reserved = 0;
        else
        {
            int required = Quote(panel);
            if (CanAfford(required)) reserved = required;
        }
        Hypothetical.Invoke(panel, new object[] { 0 });
    }

    internal static bool PaintReservation(LawsVotingController panel, int scenario)
    {
        if (panel != owner || finished) return false;
        if (reserved > 0 && (scenario == 0 || scenario == 2) && CanOffer(panel))
        {
            int required = MeasureOpposition(panel, true);
            if (required == reserved && CanAfford(required)) return true;
            reserved = 0;
        }
        if (paintedReservation)
        {
            paintedReservation = false;
            PaintParties.Invoke(panel, null);
        }
        return false;
    }

    internal static void AfterPartyRepaint(LawsVotingController panel)
    {
        if (panel != owner || finished || reserved != 0 || !paintedReservation) return;
        // Native blackmail clicks repaint party rows but leave the old total visible.
        paintedReservation = false;
        Hypothetical.Invoke(panel, new object[] { 0 });
    }

    internal static bool BeforeButton(LawsVotingController panel, int button)
    {
        if (!IsOtherProposal(panel)) return true;
        if (!finished && reserved > 0 && button >= 100 && button < 107 &&
            button - 100 != (int)Proposer.GetValue(null) && LegislativeBribery.CanToggleEvidence(panel, button - 100))
            reserved = 0;
        if (button != 0 && button != 1 && button != 6) return true;
        if (finished || (bool)Voted.GetValue(panel)) return false;
        if (PartyLegislationSettings.Enabled)
        {
            reserved = authorizedCost = 0;
            return button != 6;
        }
        if (reserved == 0 || button != 1)
        {
            reserved = 0;
            return true;
        }
        if (!CanOffer(panel)) return false;
        int required = Quote(panel);
        if (required != reserved || !CanAfford(required))
        {
            reserved = 0;
            Hypothetical.Invoke(panel, new object[] { 0 });
            return false;
        }

        AllocateFlips(required);
        authorizedCost = (int)Cost(required);
        reserved = 0;
        return true;
    }

    private static void AllocateFlips(int required)
    {
        // Allocate only existing YES votes, taking the largest bloc first and
        // allowing other parties to supply the remainder. Party positions stay intact.
        int left = required;
        Array.Clear(boughtByParty, 0, boughtByParty.Length);
        while (left > 0)
        {
            int party = -1;
            for (int i = 0; i < yesByParty.Length; i++)
                if (yesByParty[i] > 0 && (party < 0 || yesByParty[i] > yesByParty[party])) party = i;
            int take = Math.Min(left, yesByParty[party]);
            boughtByParty[party] = take;
            yesByParty[party] = 0;
            left -= take;
        }
    }

    internal static void BeginResult(LawsVotingController panel)
    {
        if (!IsOtherProposal(panel) || finished) return;
        blockedOnResult = IsBlocked(panel);
        finished = true;
        if (blockedOnResult) reserved = authorizedCost = 0;
        if (authorizedCost > 0)
        {
            game.parties[(int)game.party].money -= authorizedCost;
            paid = authorizedCost;
            authorizedCost = 0;
        }
        LegislativeBribeMenu.Refresh(panel);
    }

    internal static int CountAfterBribe(int yes, LawsVotingController panel, GameState state, int party)
    {
        return panel == owner && (paid > 0 || showingFlips) && ReferenceEquals(state, game)
            ? Math.Max(0, yes - boughtByParty[party]) : yes;
    }

    internal static long PaidCash(LawsVotingController panel)
    {
        return panel == owner ? paid : 0L;
    }

    internal static bool SkipRedundantVeto(LawsVotingController panel)
    {
        return panel == owner && (paid > 0 || showingFlips ||
            blockedOnResult || IsBlocked(panel));
    }

    internal static bool FilterAccepted(bool accepted, LawsVotingController panel)
    {
        return accepted && !WasBlocked(panel);
    }
}
