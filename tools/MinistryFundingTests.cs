using System;

internal sealed class GameState
{
    internal DateTime date = new DateTime(1992, 7, 1);
    internal int party = 0;
    internal ThisParty[] parties = { new ThisParty() };
    internal Minister[] ministers = { new Minister(), new Minister() };
}

internal sealed class ThisParty
{
    internal int money;
}

internal sealed class Minister
{
    internal int nado = 400;
    internal int have_money;
}

internal static class MinistryFundingTests
{
    private static void AssertTransfer(int initialParty, int initialBudget, int transferred)
    {
        var game = new GameState();
        game.parties[0].money = initialParty;
        game.ministers[0].have_money = initialBudget;
        MinistryFunding.BeginSettlement(game);
        MinistryFunding.TopUpFromParty(game, 0);
        if (game.parties[0].money != initialParty - 10 * transferred ||
            game.ministers[0].have_money != initialBudget + transferred ||
            game.ministers[1].have_money != 0)
            throw new InvalidOperationException("Department funding did not preserve both balances");
    }

    private static void Main()
    {
        AssertTransfer(9, 0, 0);
        AssertTransfer(19, 0, 1);
        AssertTransfer(-25, 0, 0);
        AssertTransfer(1001, 350, 50);
        AssertTransfer(int.MaxValue, int.MinValue, int.MaxValue / 10);

        var game = new GameState();
        MinistryFunding.BeginSettlement(game);
        MinistryFunding.RecordOperatingBudget(game, 0, 212f);
        MinistryFunding.RecordOperatingCharge(0, -23f);
        game.parties[0].money = 19;
        MinistryFunding.TopUpFromParty(game, 0);
        var receipt = MinistryFunding.BudgetDetails("status", game, 0, 121);
        if (!receipt.Contains("1992-07") || !receipt.Contains("国家拨款 212，固定维持费 400") ||
            !receipt.Contains("党库补贴 1，运行调整 +23"))
            throw new InvalidOperationException("Budget details did not show posted amounts");
        if (MinistryFunding.BudgetDetails("status", new GameState(), 0, 121).Contains("1992-07"))
            throw new InvalidOperationException("Previous settlement leaked into a loaded save");
    }
}
