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

    internal static void SetMultiplier(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value) || value < 1 || value > 1000) return;
        int next = (int)Math.Round(value * Units, MidpointRounding.AwayFromZero);
        Load();
        if (next == hundredths) return;
        hundredths = next;
        PlayerPrefs.SetInt(MultiplierKey, next);
        PlayerPrefs.Save();
    }
}
