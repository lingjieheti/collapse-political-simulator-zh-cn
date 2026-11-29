using System;
using System.Collections.Generic;

namespace UnityEngine
{
    internal static class PlayerPrefs
    {
        private static readonly Dictionary<string, int> Values = new Dictionary<string, int>();
        internal static int Saves;

        internal static int GetInt(string key, int fallback)
        {
            int value;
            return Values.TryGetValue(key, out value) ? value : fallback;
        }

        internal static void SetInt(string key, int value) { Values[key] = value; }
        internal static void Save() { Saves++; }
    }
}

internal static class PlayerGainSettingsTests
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Parse(string input, int expected)
    {
        int value;
        Check(PlayerGainSettings.TryParseMultiplier(input, out value) && value == expected, "Invalid parse: " + input);
    }

    private static void Main()
    {
        Check(!PlayerGainSettings.Enabled && PlayerGainSettings.Multiplier == 3f &&
            PlayerGainSettings.EffectiveMultiplier == 100, "Default setting");
        Parse("1", 100);
        Parse("1000.00", 100000);
        Parse(" 2,5 ", 250);
        Parse("3.01", 301);

        foreach (string input in new[] { null, "", "1001", "1000.01", "-5", "2e3", "1.25.0", "3.123", "0.99", "1,000" })
        {
            int invalid;
            Check(!PlayerGainSettings.TryParseMultiplier(input, out invalid), "Accepted malformed input: " + input);
        }
        Check(UnityEngine.PlayerPrefs.Saves == 0, "Parsing must not write preferences");
        PlayerGainSettings.SetMultiplier(250);
        PlayerGainSettings.SetEnabled(true);
        Check(PlayerGainSettings.EffectiveMultiplier == 250, "Committed multiplier");
        PlayerGainSettings.SetMultiplier(100100);
        Check(PlayerGainSettings.EffectiveMultiplier == 250, "Rejected value keeps the saved multiplier");
        PlayerGainSettings.SetEnabled(false);
        Check(PlayerGainSettings.EffectiveMultiplier == 100 && PlayerGainSettings.Multiplier == 2.5f, "Disabled retains rate");
        Check(UnityEngine.PlayerPrefs.Saves == 3, "Only changes are persisted");
    }
}
