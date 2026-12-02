using UnityEngine;

internal static partial class SaveNameLayout
{
    public static bool BlockDuplicateRegionProject(RegionWindowController panel, int button, bool click)
    {
        if (button < 101 || button > 107 || panel.neighbor || panel.region < 0 || panel.region >= 5)
            return false;
        var state = GlobalScript.inst.gameState;
        int[] projects = state.regions[panel.region].buildings;
        if (System.Array.IndexOf(projects, button - 101) < 0) return false;

        bool chinese = ChineseVoting();
        if (chinese && PopUpWindowManager.inst != null)
            PopUpWindowManager.inst.Show("本地区已建有这个项目，每种项目只能建设一次。");
        return chinese || click;
    }
}
