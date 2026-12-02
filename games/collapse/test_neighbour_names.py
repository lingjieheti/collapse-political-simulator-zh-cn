"""Exercise the game's map and flag naming helpers with every country and alliance combination."""
import os
from pathlib import Path
import subprocess
import tempfile
import unittest

from test_panel_feedback import method


STUBS = r'''
using System;
class Obj { public static implicit operator bool(Obj o) { return o != null; } }
class RegionWindowController : Obj {
    public int region, variant;
    public int GetNeigboursName(int index) { return variant; }
}
class MapControllerScript { public RegionWindowController regionWindowController; }
class Neighbour { public bool inSSG, inOMES; }
class IntArray {
    public int[] array = new int[7];
    public int this[int index] { get { return array[index]; } set { array[index] = value; } }
}
class State { public Neighbour[] neighbors = new Neighbour[8]; public IntArray dmz = new IntArray(); }
class GlobalScript : Obj { public static GlobalScript inst = new GlobalScript(); public State gameState = new State(); }
class LanguageManager { public static LanguageManager inst = new LanguageManager(); public string[] gui_text = new string[2777]; public bool useOldNames; }
class PopUpWindowManager : Obj {
    public static PopUpWindowManager inst = new PopUpWindowManager();
    public string text;
    public void Show(string value) { text = value; }
}
class Checks {
    static bool chinese = true;
    static bool ChineseHud() { return chinese; }
    static void Equal(object actual, object expected) {
        if (!object.Equals(actual, expected)) throw new Exception(expected + " != " + actual);
    }
'''
CASES = r'''
    static void Main() {
        var panel = new RegionWindowController();
        var map = new MapControllerScript { regionWindowController = panel };
        var rows = LanguageManager.inst.gui_text;
        var neighbors = GlobalScript.inst.gameState.neighbors;
        string[] shortNames = { "白罗斯", "波兰", "斯洛伐克", "匈牙利", "罗马尼亚", "摩尔多瓦", "乌克兰", "俄罗斯" };
        rows[2606] = "联盟甲{0}说明一"; rows[2607] = "联盟乙{0}说明二";
        for (int country = 0; country < neighbors.Length; country++) {
            var state = neighbors[country] = new Neighbour();
            panel.region = country;
            for (int variant = 3; variant <= 16; variant++) {
                panel.variant = variant;
                rows[2179 + variant] = "国 家" + variant;
                string title = "国家" + variant;
                Equal(NeighbourTitle(panel, country), title);
                Equal(NeighbourFlagTitle(null, panel), title);
                Equal(NeighbourFlagTitle("简称\n状态\n第一项", panel), title + "\n状态\n第一项");
                for (int membership = 0; membership < 4; membership++) {
                    state.inSSG = (membership & 1) != 0; state.inOMES = (membership & 2) != 0;
                    Equal(ShowNeighbourTitle(map, country), true);
                    Equal(PopUpWindowManager.inst.text, title + (state.inSSG ? "\n\n联盟甲\n说明一" : "") +
                        (state.inOMES ? "\n\n联盟乙\n说明二" : ""));
                }
                rows[2179 + variant] = " \t ";
                Equal(NeighbourTitle(panel, country), shortNames[country]);
            }
        }
        var originalRows = rows;
        LanguageManager.inst.gui_text = null;
        Equal(ShowNeighbourTitle(map, 0), true);
        Equal(PopUpWindowManager.inst.text, shortNames[0]);
        LanguageManager.inst.gui_text = originalRows;
        Equal(NeighbourTitle(panel, -1), null);
        Equal(NeighbourTitle(panel, 8), null);
        neighbors[2] = null;
        Equal(NeighbourTitle(panel, 2), null);
        string[] statuses = { "萨莱蒂安人民民主边疆区", "萨莱蒂安边疆区", "萨莱蒂" };
        for (int i = 0; i < statuses.Length; ++i) {
            rows[194+i] = statuses[i];
            GlobalScript.inst.gameState.dmz[6] = i;
            Equal(ShowSpecialRegion(5, false), true);
            Equal(PopUpWindowManager.inst.text, statuses[i]);
            Equal(ShowSpecialRegion(5, true), false);
            Equal(ShowSpecialRegion(4, false), false);
        }
        GlobalScript.inst.gameState.dmz[6] = 99;
        LanguageManager.inst.useOldNames = true;
        Equal(SpecialRegionTitle(), "小共和国");
        Equal(DiplomacyGroupTip("俄罗斯联邦\n状态", 0), "独立国家联合体（独联体）\n\n俄罗斯联邦\n状态");
        Equal(DiplomacyGroupTip(null, 1).StartsWith("维谢格拉德集团\n"), true);
        Equal(DiplomacyGroupTip(null, 2), null);
        Equal(RegionProjectCaption("没有 国家\n 项目"), "没有国家项目");
        Equal(RegionProjectCaption("建设\r\n经济 特区"), "建设经济特区");
        string item = RegionProjectChoiceCaption("经济 特区\r\n成本： 500\r\n");
        Equal(item, "经济特区  ·  成本：500");
        Equal(RegionProjectChoiceCaption(item), item);
        Equal(RegionProjectChoiceCaption(null), null);
        Equal(RegionProjectChoiceCaption("项目\n条件\n费用"), "项目\n条件\n费用");
        chinese = false;
        Equal(ShowNeighbourTitle(map, 0), false);
        Equal(ShowSpecialRegion(5, false), false);
        Equal(NeighbourFlagTitle("Native", panel), "Native");
        Equal(DiplomacyGroupTip("Native", 1), "Native");
    }
}
'''


class NeighbourNameTests(unittest.TestCase):
    @unittest.skipUnless(os.name == 'nt', 'Windows .NET Framework compiler required')
    def test_map_flag_and_diplomacy_names(self):
        names = ('NeighbourTitle', 'ShowNeighbourTitle', 'SpecialRegionTitle', 'ShowSpecialRegion', 'NeighbourFlagTitle',
                 'DiplomacyGroupTip', 'RegionProjectCaption', 'RegionProjectChoiceCaption')
        code = STUBS + '\n'.join(method('NeighbourNames.cs', name) for name in names) + CASES
        compiler = Path(os.environ['SystemRoot']) / 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
        with tempfile.TemporaryDirectory() as temp:
            source = Path(temp) / 'NeighbourNames.cs'
            exe = Path(temp) / 'NeighbourNames.exe'
            source.write_text(code, encoding='utf-8')
            subprocess.run([compiler, '/nologo', '/codepage:65001', '/out:' + str(exe), source], check=True)
            subprocess.run([exe], check=True, timeout=15)


if __name__ == '__main__':
    unittest.main()
