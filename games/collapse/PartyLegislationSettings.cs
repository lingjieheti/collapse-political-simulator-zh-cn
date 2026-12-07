using UnityEngine;

public static class PartyLegislationSettings
{
    private const string EnabledKey = "collapse-zh.party-legislation.block-other-parties";

    public static bool Enabled
    {
        get { return PlayerPrefs.GetInt(EnabledKey, 0) == 1; }
        set
        {
            if (value == Enabled) return;
            PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0);
            PlayerPrefs.Save();
            LegislativeBribeMenu.RefreshAfterLegislationSettingChange();
        }
    }
}
