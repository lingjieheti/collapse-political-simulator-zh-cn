using System;
using UnityEngine;

internal static class PlayerGainSettings
{
    private const string EnabledKey = "collapse-zh.player-gains.enabled";
    private const string MultiplierKey = "collapse-zh.player-gains.multiplier-hundredths";
    internal const int Units = 100;
    private const int DefaultMultiplier = 300;
    private const int MaximumMultiplier = 1000 * Units;

    private static bool loaded;
    private static bool enabled;
    private static int hundredths;

    internal static bool Enabled
    {
        get { Load(); return enabled; }
    }

    internal static float Multiplier
    {
        get { Load(); return hundredths / (float)Units; }
    }

    internal static int EffectiveMultiplier
    {
        get { Load(); return enabled ? hundredths : Units; }
    }

    private static void Load()
    {
        if (loaded) return;
        enabled = PlayerPrefs.GetInt(EnabledKey, 0) == 1;
        hundredths = Math.Max(Units, Math.Min(MaximumMultiplier, PlayerPrefs.GetInt(MultiplierKey, DefaultMultiplier)));
        loaded = true;
    }

    internal static void SetEnabled(bool value)
    {
        Load();
        if (value == enabled) return;
        enabled = value;
        PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    internal static bool TryParseMultiplier(string input, out int result)
    {
        result = 0;
        if (String.IsNullOrWhiteSpace(input)) return false;
        int whole = 0;
        int decimals = 0;
        int wholeDigits = 0;
        int decimalDigits = -1;
        foreach (char character in input.Trim())
        {
            if (character == '.' || character == ',')
            {
                if (decimalDigits >= 0 || wholeDigits == 0) return false;
                decimalDigits = 0;
            }
            else if (character < '0' || character > '9') return false;
            else if (decimalDigits < 0)
            {
                if (++wholeDigits > 4) return false;
                whole = whole * 10 + character - '0';
            }
            else
            {
                if (++decimalDigits > 2) return false;
                decimals = decimals * 10 + character - '0';
            }
        }

        if (decimalDigits == 0) return false;
        if (decimalDigits == 1) decimals *= 10;
        int value = whole * Units + decimals;
        if (value < Units || value > MaximumMultiplier) return false;
        result = value;
        return true;
    }

    internal static void SetMultiplier(int next)
    {
        if (next < Units || next > MaximumMultiplier) return;
        Load();
        if (next == hundredths) return;
        hundredths = next;
        PlayerPrefs.SetInt(MultiplierKey, next);
        PlayerPrefs.Save();
    }
}
