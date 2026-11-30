using System;
using System.Globalization;

internal static class MinistryFunding
{
    private const int PartyUnitsPerBudgetUnit = 10;
    private static readonly WeakReference settledGame = new WeakReference(null);
    private static DateTime settlementDate;
    private static int[] stateGrants;
    private static int[] operatingCosts;
    private static int[] operatingCharges;
    private static int[] partyGrants;

    internal static void BeginSettlement(GameState game)
    {
        settledGame.Target = game;
        settlementDate = game.date;
        int count = game.ministers.Length;
        stateGrants = new int[count];
        operatingCosts = new int[count];
        operatingCharges = new int[count];
        partyGrants = new int[count];
    }

    internal static void RecordOperatingCharge(int index, float charge)
    {
        operatingCharges[index] = (int)charge;
    }

    internal static void RecordOperatingBudget(GameState game, int index, float grant)
    {
        stateGrants[index] = (int)grant;
        operatingCosts[index] = game.ministers[index].nado;
    }

    // The native call site already requires that this department is controlled
    // by the player, opted in, and below its budget target after settlement.
    internal static void TopUpFromParty(GameState game, int index)
    {
        var party = game.parties[(int)game.party];
        var ministry = game.ministers[index];
        long needed = (long)ministry.nado - ministry.have_money;
        int amount = (int)Math.Min(needed, party.money / PartyUnitsPerBudgetUnit);
        if (amount <= 0) return;

        party.money -= amount * PartyUnitsPerBudgetUnit;
        ministry.have_money += amount;
        partyGrants[index] = amount;
    }

    internal static string BudgetDetails(string status, GameState game, int index, int button)
    {
        if (button == 120)
            status += "\n部门余额不足下月维持费时，从党库补足。";
        if (!ReferenceEquals(settledGame.Target, game))
            return status + "\n每月固定维持费 " + game.ministers[index].nado;

        string date = settlementDate.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        string adjustment = (-(long)operatingCharges[index]).ToString("+0;-0;0", CultureInfo.InvariantCulture);
        return status + "\n" + date + " 月结  国家拨款 " + stateGrants[index] + "，固定维持费 " + operatingCosts[index] +
            "\n党库补贴 " + partyGrants[index] + "，运行调整 " + adjustment;
    }
}
