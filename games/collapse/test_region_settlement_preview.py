"""Regression cases for the signed Chinese regional project previews."""
import os
from pathlib import Path
import subprocess
import tempfile
import unittest

from test_panel_feedback import method


STUBS = r'''
using System;
using System.Globalization;
class IntArray {
    public int min = 0, max = 1000;
    public int[] data = new int[8];
    public int this[int index] { get { return data[index]; } set { data[index] = value; } }
}
class Faction { public IntArray rel = new IntArray(), data = new IntArray(); }
class GameState { public int budget, party = 0; public Faction[] factions = new Faction[7]; }
class LanguageManager {
    public static LanguageManager inst = new LanguageManager();
    public string GetFactionName(int i) { return "派系" + i; }
}
class Check {
    static int multiplier = 100;
    static int RegionGainHundredths() { return multiplier; }
    static void Has(string value, string part) { if (!value.Contains(part)) throw new Exception(value + " missing " + part); }
'''
CASES = r'''
    static void Main() {
        var s = new GameState();
        for (int i=0;i<s.factions.Length;i++) s.factions[i] = new Faction();
        int[] balances = { -1000,-99,0,99,1000 };
        string[] changes = { "-10","0","0","0","+10" };
        for (int i=0;i<balances.Length;i++) {
            s.budget=balances[i];
            Has(RegionProjectMonth(s,0,0), "变动 " + changes[i] + "。");
        }
        s.factions[0].data[4]=500;
        s.factions[4].data[4]=750;
        Has(RegionFactionSettlement(s,1,true),"75.0 → 55.0（-20.0）");
        s.factions[4].data[4]=250;
        Has(RegionFactionSettlement(s,1,true),"25.0 → 55.0（+30.0）");
        if (RegionFactionSettlement(s,2,true)!="" || RegionFactionSettlement(s,5,false)!="") throw new Exception();
        multiplier=300;
        Has(RegionFactionSettlement(s,1,true),"与本党关系 +30.0");
        s.factions[4].rel[0]=980;
        Has(RegionFactionSettlement(s,1,true),"与本党关系 +2.0");
        Has(RegionProjectMonth(s,5,0),"关系 +15.0");
        Has(RegionProjectMonth(s,5,1),"关系 +5.0");
    }
}
'''


class RegionSettlementPreviewTests(unittest.TestCase):
    @unittest.skipUnless(os.name == 'nt', 'Windows .NET Framework compiler required')
    def test_negative_budget_relative_influence_and_gain_perspective(self):
        names = ('RegionGain', 'RegionNumber', 'RegionSigned', 'RegionBoundedChange',
                 'RegionFactionSettlement', 'RegionProjectMonth')
        code = STUBS + '\n'.join(method('RegionSettlementPreview.cs', name) for name in names) + CASES
        compiler = Path(os.environ['SystemRoot']) / 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
        with tempfile.TemporaryDirectory() as temp:
            source = Path(temp) / 'Checks.cs'
            exe = source.with_suffix('.exe')
            source.write_text(code, encoding='utf-8')
            subprocess.run([compiler, '/nologo', '/codepage:65001', '/out:'+str(exe), source], check=True)
            subprocess.run([exe], check=True, timeout=15)


if __name__ == '__main__':
    unittest.main()
