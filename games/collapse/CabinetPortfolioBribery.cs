internal static class CabinetPortfolioBribery
{
    private static MinistrySelectController owner;
    private static GameState currentGame;
    private static int[] currentOwners;
    private static int player;
    private static int reserved = -1;

    internal static int PriceFor(int office)
    {
        return office > 0 && office < CoalitionFormationLogic.PORTFOLIO_VALUE.Length
            ? CoalitionFormationLogic.PORTFOLIO_VALUE[office] * LegislativeBribery.Price : 0;
    }

    private static bool IsCurrent(MinistrySelectController panel)
    {
        return panel != null && panel == owner && currentGame != null && GlobalScript.inst != null &&
            object.ReferenceEquals(GlobalScript.inst.gameState, currentGame) && (int)currentGame.party == player;
    }

    private static bool IsEligible(int office)
    {
        if (PriceFor(office) <= 0 || office >= currentOwners.Length || office >= currentGame.ministers.Length)
            return false;
        int party = currentOwners[office];
        return (uint)party < (uint)currentGame.parties.Length && party != player;
    }

    internal static void Show(MinistrySelectController panel, int[] owners, bool oldAuction)
    {
        var game = GlobalScript.inst == null ? null : GlobalScript.inst.gameState;
        if (game == null || owners == null || game.deputies[(int)game.party] <= 0)
        {
            if (panel == owner) reserved = -1;
            CabinetPortfolioBribeMenu.Hide(panel);
            return;
        }

        if (!IsCurrent(panel) || !object.ReferenceEquals(owners, currentOwners))
        {
            owner = panel;
            currentGame = game;
            currentOwners = owners;
            player = (int)game.party;
            reserved = -1;
        }
        if (reserved >= 0 && !IsEligible(reserved)) reserved = -1;
        CabinetPortfolioBribeMenu.Refresh(panel, owners, oldAuction);
    }

    internal static int ReservedOffice(MinistrySelectController panel)
    {
        return IsCurrent(panel) ? reserved : -1;
    }

    internal static bool TryReserve(MinistrySelectController panel, int office)
    {
        if (!IsCurrent(panel) || currentGame.deputies[player] <= 0) return false;
        if (office >= 0 && office == reserved)
        {
            reserved = -1;
            return true;
        }
        if (!IsEligible(office) || currentGame.parties[player].money < PriceFor(office)) return false;
        reserved = office;
        return true;
    }

    internal static void Settle(MinistrySelectController panel, int[] owners)
    {
        if (!IsCurrent(panel) || !object.ReferenceEquals(owners, currentOwners) || reserved < 0) return;
        int office = reserved;
        reserved = -1;
        if (currentGame.deputies[player] <= 0 || !IsEligible(office)) return;
        int cost = PriceFor(office);
        var party = currentGame.parties[player];
        var minister = currentGame.ministers[office];
        if (party.money < cost || minister.owner != owners[office]) return;

        // The normal allocation has already settled. Only the department changes hands.
        owners[office] = player;
        minister.owner = player;
        party.money -= cost;
    }
}
