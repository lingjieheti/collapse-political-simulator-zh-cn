internal static class MediaBanTarget
{
    // In older saves 0 means no ban and 1 through 6 are the original party IDs.
    // Use the one remaining value for party 0 so pending saves need no migration.
    internal static int Encode(int party)
    {
        return party == 0 ? 7 : party;
    }

    internal static int Consume(GameState game)
    {
        int stored = game.somethings[404];
        game.somethings[404] = 0;
        if (stored == 7) return 0;
        if (stored >= 1 && stored <= 6) return stored;
        return (int)game.party;
    }
}
