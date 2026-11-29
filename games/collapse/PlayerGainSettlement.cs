using System;

internal static class PlayerGainSettlement
{
    private const int FullSupport = 1000;
    private static GameState initializing;

    internal static void InitializeBudget(GameState game, bool monthly)
    {
        var previous = initializing;
        initializing = game;
        try { GameUtils.FormBudget(game, monthly); }
        finally { initializing = previous; }
    }

    private static GameState CurrentGame()
    {
        var global = GlobalScript.inst;
        if (ReferenceEquals(global, null)) return null;
        var game = global.gameState;
        if (game == null || ReferenceEquals(game, initializing) || game.parties == null ||
            (uint)game.party >= (uint)game.parties.Length) return null;
        return game;
    }

    private static GameState ActiveGame()
    {
        var game = CurrentGame();
        return game == null || PlayerGainSettings.EffectiveMultiplier == PlayerGainSettings.Units ? null : game;
    }

    private static long ScalePositiveDelta(long delta)
    {
        int multiplier = PlayerGainSettings.EffectiveMultiplier;
        return (delta * multiplier + PlayerGainSettings.Units / 2) / PlayerGainSettings.Units;
    }

    private static int RaiseGain(int previous, int proposed)
    {
        long increased = previous + ScalePositiveDelta((long)proposed - previous);
        return (int)Math.Min(int.MaxValue, increased);
    }

    private static int SettleCurrency(ThisParty party, int previous, long proposed)
    {
        if (proposed <= previous && proposed >= int.MinValue) return (int)proposed;
        var game = CurrentGame();
        if (game == null || !ReferenceEquals(game.parties[(int)game.party], party))
            return unchecked((int)proposed);

        // Form the original addition or subtraction in 64 bits, before any
        // overflow can turn a legitimate increase into an apparent expense.
        long result = proposed > previous ? previous + ScalePositiveDelta(proposed - previous) : proposed;
        return (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, result));
    }

    internal static void AddMoney(ThisParty party, int left, int right)
    {
        party.money = SettleCurrency(party, party.money, (long)left + right);
    }

    internal static void SubtractMoney(ThisParty party, int left, int right)
    {
        party.money = SettleCurrency(party, party.money, (long)left - right);
    }

    internal static void AddAdmin(ThisParty party, int left, int right)
    {
        party.admin = SettleCurrency(party, party.admin, (long)left + right);
    }

    internal static void SubtractAdmin(ThisParty party, int left, int right)
    {
        party.admin = SettleCurrency(party, party.admin, (long)left - right);
    }

    internal static int PercentOfBalance(int balance, int rate)
    {
        return (int)((long)balance * rate / 100);
    }

    private static bool IsPlayerMetric(GameState game, IntArray array, int index)
    {
        var party = game.parties[(int)game.party];
        if (index == 0 && party != null && ReferenceEquals(party.data, array)) return true;
        if (index != (int)game.party || game.factions == null) return false;

        foreach (var faction in game.factions)
            if (faction != null && ReferenceEquals(faction.rel, array)) return true;
        return false;
    }

    internal static void StoreMetric(IntArray array, int index, int proposed)
    {
        var game = ActiveGame();
        if (game != null && IsPlayerMetric(game, array, index))
        {
            int previous = array[index];
            if (proposed > previous) proposed = RaiseGain(previous, proposed);
        }
        array[index] = proposed;
    }

    private static bool IsRegionalSupport(GameState game, Support support)
    {
        if (game.regions == null) return false;
        foreach (var region in game.regions)
        {
            if (region == null || region.class_support == null) continue;
            foreach (var classSupport in region.class_support)
                if (ReferenceEquals(classSupport, support)) return true;
        }
        return false;
    }

    private static int ScaleSupport(GameState game, Support support, int party, int delta)
    {
        return delta > 0 && game != null && (int)game.party == party && IsRegionalSupport(game, support)
            ? (int)Math.Min(FullSupport, ScalePositiveDelta(delta))
            : delta;
    }

    internal static void AddSupport(Support support, int party, int delta)
    {
        support.Add(party, ScaleSupport(ActiveGame(), support, party, delta));
    }

    internal static void AddSupport(Support support, int party, int delta, int redistribution)
    {
        support.Add(party, ScaleSupport(ActiveGame(), support, party, delta), redistribution);
    }

    internal static void AddSupport(Support support, int[] deltas)
    {
        var game = ActiveGame();
        support.Add(game != null && IsRegionalSupport(game, support) ? ScaleVector(deltas, game) : deltas);
    }

    // The reform recalculates support after normalization using the same delta vector.
    internal static int[] ReformSupportDeltas(int[] deltas, GameState game)
    {
        return ReferenceEquals(game, ActiveGame()) && game != null ? ScaleVector(deltas, game) : deltas;
    }

    private static int[] ScaleVector(int[] deltas, GameState game)
    {
        int party = (int)game.party;
        if (deltas == null || party >= deltas.Length || deltas[party] <= 0) return deltas;
        var copy = (int[])deltas.Clone();
        copy[party] = (int)Math.Min(FullSupport, ScalePositiveDelta(copy[party]));
        return copy;
    }

    internal static void RemoveSupport(Support support, int party, int delta)
    {
        if (delta < 0 && delta != int.MinValue)
            delta = -ScaleSupport(ActiveGame(), support, party, -delta);
        support.Remove(party, delta);
    }

    internal static void RemoveSupport(Support support, int party, int delta, int redistribution)
    {
        if (delta < 0 && delta != int.MinValue)
            delta = -ScaleSupport(ActiveGame(), support, party, -delta);
        support.Remove(party, delta, redistribution);
    }
}
