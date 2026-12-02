"""Check the regional hover/availability rules against the stock action thresholds."""
import os
from pathlib import Path
import subprocess
import tempfile
import unittest

from test_panel_feedback import method


HARNESS = r'''
using System;
using System.Text;
enum Party { socialist, conservative }
class Account { public int admin, money; }
class District { public int[] data = new int[9]; public bool frauds; }
class Minister { public int owner; }
class State {
    public Party party = Party.conservative;
    public int prez_num;
    public DateTime next_elections = new DateTime(1992,4,1);
    public District[] regions = { new District() };
    public Account[] parties = { new Account(), new Account() };
    public Minister[] ministers = { new Minister() };
    public int[] dmz = new int[7], laws = new int[20], somethings = new int[9];
    public bool[] access = new bool[4], events_done = new bool[81];
}
class RegionWindowController { public int region; public bool neighbor; }
class GlobalScript { public static GlobalScript inst = new GlobalScript(); public State gameState = new State(); }
class LanguageManager { public static LanguageManager inst = new LanguageManager(); public string[] gui_text = new string[2800]; }
class GameUtils { public static bool HasPortfolioAccess(State s, int i) { return s.access[i]; } }
class Checks {
    static bool ChineseHud() { return true; }
    static void Require(bool ok) { if (!ok) throw new Exception("condition mismatch"); }
    static void Expect(RegionWindowController p, int code, bool enabled) {
        var tip = new StringBuilder();
        Require(RegionActionAvailable(p, code, tip) == enabled);
        Require(RegionActionAvailable(p, code, null) == enabled);
        Require(tip.ToString().Contains("☐") == !enabled);
    }
'''
CASES = r'''
    static void Main() {
        var s = GlobalScript.inst.gameState;
        var p = new RegionWindowController();
        var a = s.parties[1];
        for (int i=0;i<2800;i++) LanguageManager.inst.gui_text[i]="row" + i;
        s.regions[0].data[0]=1;
        s.regions[0].data[7]=100;
        a.money=a.admin=99;
        Expect(p,7,false); Expect(p,8,false); Expect(p,9,false);
        a.money=a.admin=100; s.access[3]=true;
        for (int i=7;i<=18;i++) Expect(p,i,true);
        s.regions[0].frauds=true;
        for (int i=7;i<=9;i++) Expect(p,i,false);
        s.regions[0].data[7]=2;
        for (int i=10;i<=15;i++) Expect(p,i,i!=12);
        a.money=10;
        Expect(p,16,true); Expect(p,17,false); Expect(p,18,true);
        Require(RegionActionConditions("",p,17).Contains("row217"));
        a.money=9; Expect(p,16,false); Expect(p,18,false);
        a.admin=9; Expect(p,10,false);
        s.regions[0].data[0]=0; a.money=a.admin=100;
        for (int i=7;i<=18;i++) Expect(p,i,false);
        p.region=5;
        for (int i=30;i<=41;i++) Expect(p,i,false);
        s.events_done[80]=true; s.dmz[3]=99; s.dmz[5]=10;
        Expect(p,39,false); Expect(p,40,true); Expect(p,41,true);
        Require(RegionActionConditions("",p,40).Contains("row217"));
        s.prez_num=1;
        for (int i=30;i<=41;i++) Expect(p,i,true);
        s.somethings[7]=1;
        for (int i=36;i<=38;i++) Expect(p,i,false);
        s.dmz[3]=2; Expect(p,32,false);
        a.money=99; Expect(p,40,false);
        s.laws[19]=4; Expect(p,30,false);
        s.laws[19]=3; Expect(p,30,true); s.prez_num=0; Expect(p,30,false);
        s.ministers[0].owner=1; Expect(p,30,true);
        s.laws[19]=4; Expect(p,30,true);
        s.party=Party.socialist; s.ministers[0].owner=0; s.somethings[7]=0;
        Expect(p,33,false); Expect(p,38,false); Expect(p,41,false);
        Expect(p,34,true); Expect(p,37,true);
        p.neighbor=true;
        Require(RegionActionConditions("native",p,40)=="native");
    }
}
'''


class RegionActionTests(unittest.TestCase):
    @unittest.skipUnless(os.name == 'nt', 'Windows .NET Framework compiler required')
    def test_hover_matches_resource_authority_and_party_gates(self):
        code = HARNESS + '\n'.join(method('RegionActionFeedback.cs', name) for name in
                                  ('RegionRequirement', 'RegionActionAvailable', 'RegionActionConditions')) + CASES
        compiler = Path(os.environ['SystemRoot']) / 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
        with tempfile.TemporaryDirectory() as directory:
            source = Path(directory) / 'RegionActionTests.cs'
            exe = source.with_suffix('.exe')
            source.write_text(code, encoding='utf-8')
            subprocess.run([compiler, '/nologo', '/codepage:65001', '/out:'+str(exe), source], check=True)
            subprocess.run([exe], check=True, timeout=15)


if __name__ == '__main__':
    unittest.main()
